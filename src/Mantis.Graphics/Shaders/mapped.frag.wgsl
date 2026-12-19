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
    weatherData: array<vec4<f32>, 20>,
    reflectionMatrices: array<mat4x4<f32>, 4>,
    reflectionData: array<vec4<f32>, 12>,
}

@id(1) override NO_CONTACT_SHADOWS: bool = false;
@id(2) override NO_CLOUD_SHADOWS: bool = false;
@id(0) override NO_CASCADES: bool = false;
@id(3) override NO_WEATHER: bool = false;
@id(9) override NO_DEBUG_VIEWS: bool = false;
@id(5) override NO_SCREEN_REFLECTIONS: bool = false;
@id(6) override NO_SCREEN_OCCLUSION: bool = false;
@id(7) override NO_PROBES: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;
@id(4) override NO_LOCAL_LIGHTS: bool = false;

var<private> mapRegion_1: vec4<f32>;
var<private> coord_1: vec4<f32>;
var<private> gl_FrontFacing_1: bool;
var<private> baseFactor_1: vec4<f32>;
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
var<uniform> unnamed: LocalLighting;
var<private> camera_1: vec4<f32>;
@group(2) @binding(18)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(19)
var sceneDepthSampler: sampler;
var<private> screenPosition_1: vec4<f32>;
var<private> world_1: vec3<f32>;
var<private> sun_1: vec4<f32>;
var<private> shadowCoord_1: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceNormal_1: vec3<f32>;
var<private> emissionNormal_1: vec4<f32>;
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
var<private> surfaceMode_1: vec4<f32>;
@group(2) @binding(22)
var ambientOcclusionTexture: texture_2d<f32>;
@group(2) @binding(23)
var ambientOcclusionSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> fog_1: vec4<f32>;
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
var<private> metalRoughOcclusion_1: vec4<f32>;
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

    let _e272 = screenPosition_1[3u];
    reach = _e272;
    let _e273 = reach;
    if (_e273 <= 0f) {
        return 1f;
    }
    let _e275 = screenPosition_1;
    let _e278 = screenPosition_1[2u];
    ndc = (_e275.xy / vec2(_e278));
    let _e281 = ndc;
    uv = ((_e281 * 0.5f) + vec2(0.5f));
    let _e286 = uv[1u];
    uv[1u] = (1f - _e286);
    let _e289 = uv;
    let _e290 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e289, 0f);
    d = _e290.x;
    let _e292 = d;
    if (_e292 >= 1f) {
        return 1f;
    }
    let _e295 = unnamed.cameraInverse;
    let _e296 = ndc;
    let _e297 = d;
    hit = (_e295 * vec4<f32>(_e296.x, _e296.y, _e297, 1f));
    let _e303 = hit[3u];
    let _e304 = hit;
    let _e307 = (_e304.xyz / vec3(_e303));
    hit[0u] = _e307.x;
    hit[1u] = _e307.y;
    hit[2u] = _e307.z;
    let _e314 = hit;
    let _e316 = world_1;
    behind = (_e314.xyz - _e316);
    let _e318 = behind;
    let _e319 = world_1;
    let _e320 = camera_1;
    if (dot(_e318, (_e319 - _e320.xyz)) > 0f) {
        let _e325 = behind;
        local = length(_e325);
    } else {
        local = 0f;
    }
    let _e327 = local;
    gap = _e327;
    let _e328 = reach;
    let _e329 = gap;
    return smoothstep(0f, _e328, _e329);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e264 = mapRegion_1[3u];
    return ((i32(_e264) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e264 = (*c);
    (*c) = clamp(_e264, vec3(0f), vec3(1f));
    let _e268 = (*c);
    let _e273 = (*c);
    let _e275 = (*c);
    return select(((pow(_e268, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e273 * 12.92f), (_e275 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e264 = (*c_1);
    let _e270 = (*c_1);
    let _e273 = (*c_1);
    return select(pow(((_e264 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e270 / vec3(12.92f)), (_e273 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_4122_: bool;

    let _e278 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e278));
    let _e281 = gl_FragCoord_1;
    let _e283 = size;
    uv_1 = (_e281.xy / _e283);
    let _e286 = surfaceMode_1[3u];
    if (_e286 > 0f) {
        let _e288 = (*v);
        let _e290 = (*n);
        let _e292 = surfaceMode_1[2u];
        ray = refract(-(_e288), _e290, (1f / max(_e292, 1f)));
        let _e297 = unnamed.cameraViewProjection;
        let _e298 = world_1;
        entry = (_e297 * vec4<f32>(_e298.x, _e298.y, _e298.z, 1f));
        let _e305 = unnamed.cameraViewProjection;
        let _e306 = world_1;
        let _e307 = ray;
        let _e309 = surfaceMode_1[3u];
        let _e311 = (_e306 + (_e307 * _e309));
        exitClip = (_e305 * vec4<f32>(_e311.x, _e311.y, _e311.z, 1f));
        let _e318 = entry[3u];
        let _e319 = (_e318 > 0f);
        phi_4122_ = _e319;
        if _e319 {
            let _e321 = exitClip[3u];
            phi_4122_ = (_e321 > 0f);
        }
        let _e324 = phi_4122_;
        if _e324 {
            let _e325 = exitClip;
            let _e328 = exitClip[3u];
            let _e331 = entry;
            let _e334 = entry[3u];
            screenShift = (((_e325.xy / vec2(_e328)) - (_e331.xy / vec2(_e334))) * 0.5f);
            let _e340 = screenShift[1u];
            screenShift[1u] = -(_e340);
            let _e343 = screenShift;
            let _e344 = uv_1;
            uv_1 = (_e344 + _e343);
        }
    }
    let _e346 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e346));
    let _e351 = uv_1;
    let _e352 = size;
    let _e355 = limit;
    let _e357 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e351, (vec2(0.5f) / _e352), _e355));
    c_2 = _e357.xyz;
    let _e359 = (*roughness);
    let _e360 = (*roughness);
    let _e364 = size[1u];
    blurTexels = (((_e359 * _e360) * 0.02f) * _e364);
    let _e366 = blurTexels;
    if (_e366 >= 1f) {
        let _e368 = blurTexels;
        let _e369 = size;
        step_ = (vec2(_e368) / _e369);
        let _e372 = uv_1;
        let _e374 = step_[0u];
        let _e376 = step_[1u];
        let _e379 = size;
        let _e382 = limit;
        let _e384 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e372 + vec2<f32>(_e374, _e376)), (vec2(0.5f) / _e379), _e382));
        let _e386 = c_2;
        c_2 = (_e386 + _e384.xyz);
        let _e388 = uv_1;
        let _e390 = step_[0u];
        let _e393 = step_[1u];
        let _e396 = size;
        let _e399 = limit;
        let _e401 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e388 + vec2<f32>(-(_e390), _e393)), (vec2(0.5f) / _e396), _e399));
        let _e403 = c_2;
        c_2 = (_e403 + _e401.xyz);
        let _e405 = uv_1;
        let _e407 = step_[0u];
        let _e409 = step_[1u];
        let _e413 = size;
        let _e416 = limit;
        let _e418 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e405 + vec2<f32>(_e407, -(_e409))), (vec2(0.5f) / _e413), _e416));
        let _e420 = c_2;
        c_2 = (_e420 + _e418.xyz);
        let _e422 = uv_1;
        let _e423 = step_;
        let _e425 = size;
        let _e428 = limit;
        let _e430 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e422 - _e423), (vec2(0.5f) / _e425), _e428));
        let _e432 = c_2;
        c_2 = (_e432 + _e430.xyz);
        let _e434 = c_2;
        c_2 = (_e434 * 0.2f);
    }
    let _e437 = surfaceMode_1[1u];
    if (_e437 > 0.5f) {
        let _e439 = c_2;
        local_1 = _e439;
    } else {
        let _e440 = c_2;
        param = _e440;
        let _e441 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e441;
    }
    let _e442 = local_1;
    return _e442;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e266 = sun_1;
    let _e268 = sun_1;
    if (dot(_e266.xyz, _e268.xyz) > 0.00000000000000000001f) {
        let _e272 = (*light);
        local_2 = (0.74f * (1f - pow(_e272, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e276 = local_2;
    away = _e276;
    let _e277 = fog_1;
    let _e279 = away;
    return mix(_e277.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e279));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_1: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e272 = fog_1[3u];
    if (_e272 <= 0f) {
        let _e274 = (*c_3);
        return _e274;
    }
    let _e275 = world_1;
    let _e276 = camera_1;
    path = (_e275 - _e276.xyz);
    let _e279 = path;
    dist = length(_e279);
    let _e281 = path;
    let _e282 = dist;
    let _e286 = sun_1;
    light_1 = max(0f, dot((_e281 / vec3(max(_e282, 0.001f))), _e286.xyz));
    let _e291 = fog_1[3u];
    let _e293 = dist;
    let _e298 = world_1[1u];
    air = (1f - exp(((-(_e291) * max(0f, (_e293 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e298 * 0.05f)), 0f, 1f))))));
    let _e307 = light_1;
    param_1 = _e307;
    let _e308 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e308;
    let _e309 = light_1;
    let _e312 = light_1;
    let _e317 = airColor;
    airColor = (_e317 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e309, 38f)) + (0.29f * pow(_e312, 7f)))));
    let _e319 = (*c_3);
    let _e320 = airColor;
    param_2 = _e320;
    let _e321 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e322 = air;
    return mix(_e319, _e321, vec3(_e322));
}

fn debugDraw_u0028_() -> i32 {
    let _e264 = mapRegion_1[3u];
    return (i32(_e264) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e277 = (*view);
    if (_e277 == 1i) {
        let _e279 = (*base);
        param_3 = _e279;
        let _e280 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e280;
    } else {
        let _e281 = (*view);
        if (_e281 == 2i) {
            let _e283 = (*n_1);
            c_4 = clamp(((_e283 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e290 = (*view);
            if (_e290 == 3i) {
                let _e292 = (*roughness_1);
                c_4 = vec3(_e292);
            } else {
                let _e294 = (*view);
                if (_e294 == 4i) {
                    let _e296 = world_1;
                    let _e297 = camera_1;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e296, _e297.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e306 = (*view);
                    if (_e306 == 5i) {
                        let _e308 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e308 + 1i)) * 10368889u) & 16777215u);
                        let _e313 = id;
                        let _e317 = id;
                        let _e322 = id;
                        c_4 = (vec3<f32>(f32((_e313 >> u32(16i))), f32(((_e317 >> u32(8i)) & 255u)), f32((_e322 & 255u))) / vec3(255f));
                    } else {
                        let _e328 = (*view);
                        if (_e328 == 6i) {
                            let _e330 = (*direct);
                            param_4 = _e330;
                            let _e331 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e331;
                        } else {
                            let _e332 = (*view);
                            if (_e332 == 7i) {
                                let _e334 = (*indirect);
                                param_5 = _e334;
                                let _e335 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e335;
                            } else {
                                let _e336 = (*view);
                                if (_e336 == 8i) {
                                    let _e338 = (*reflection);
                                    param_6 = _e338;
                                    let _e339 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e339;
                                } else {
                                    let _e340 = (*view);
                                    if (_e340 == 9i) {
                                        let _e342 = (*shadow);
                                        c_4 = vec3(_e342);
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
    let _e344 = c_4;
    return vec4<f32>(_e344.x, _e344.y, _e344.z, 1f);
}

fn shelterCover_u0028_vf3_u003b(p: ptr<function, vec3<f32>>) -> f32 {
    var count: i32;
    var slant: vec2<f32>;
    var cover: f32;
    var i: i32;
    var lo: vec3<f32>;
    var hi: vec3<f32>;
    var h: f32;
    var q: vec2<f32>;
    var inside: f32;
    var edge: f32;

    let _e277 = unnamed.weatherData[1i][3u];
    count = i32(_e277);
    let _e281 = unnamed.weatherData[2i];
    let _e286 = unnamed.weatherData[3i][3u];
    slant = (_e281.xy / vec2(max(_e286, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e290 = i;
        if (_e290 < 8i) {
            let _e292 = i;
            let _e293 = count;
            if (_e292 >= _e293) {
                break;
            }
            let _e295 = i;
            let _e300 = unnamed.weatherData[(4i + (2i * _e295))];
            lo = _e300.xyz;
            let _e302 = i;
            let _e307 = unnamed.weatherData[(5i + (2i * _e302))];
            hi = _e307.xyz;
            let _e310 = lo[1u];
            let _e312 = (*p)[1u];
            h = (_e310 - _e312);
            let _e314 = h;
            if (_e314 < 0f) {
                continue;
            }
            let _e316 = (*p);
            let _e318 = slant;
            let _e319 = h;
            q = (_e316.xz - (_e318 * _e319));
            let _e323 = q[0u];
            let _e325 = lo[0u];
            let _e328 = hi[0u];
            let _e330 = q[0u];
            let _e334 = q[1u];
            let _e336 = lo[2u];
            let _e339 = hi[2u];
            let _e341 = q[1u];
            inside = min(min((_e323 - _e325), (_e328 - _e330)), min((_e334 - _e336), (_e339 - _e341)));
            let _e345 = h;
            edge = (0.08f + (0.03f * _e345));
            let _e348 = cover;
            let _e349 = edge;
            let _e351 = edge;
            let _e352 = inside;
            cover = max(_e348, smoothstep(-(_e349), _e351, _e352));
            continue;
        } else {
            break;
        }
        continuing {
            let _e355 = i;
            i = (_e355 + 1i);
        }
    }
    let _e357 = cover;
    return _e357;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e273 = unnamed.weatherData[1i][2u];
    flash = _e273;
    let _e274 = flash;
    if (NO_WEATHER || (_e274 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e277 = world_1;
    param_7 = _e277;
    let _e278 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e278));
    let _e281 = flash;
    let _e282 = open;
    let _e286 = unnamed.weatherData[3i];
    let _e289 = (*base_1);
    let _e291 = (*metallic);
    let _e294 = (*ao);
    let _e297 = (*n_2)[1u];
    return (((((_e286.xyz * (_e281 * _e282)) * _e289) * (1f - _e291)) * _e294) * (0.35f + (0.65f * max(_e297, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e265 = (*uv_2);
    let _e266 = (*pitch);
    let _e271 = (*pitch);
    return ((vec2(1f) + (_e265 * (_e266 - 2f))) / vec2(_e271));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_1976_: bool;

    let _e265 = (*ray_1);
    a = abs(_e265);
    let _e268 = a[0u];
    let _e270 = a[1u];
    let _e271 = (_e268 >= _e270);
    phi_1976_ = _e271;
    if _e271 {
        let _e273 = a[0u];
        let _e275 = a[2u];
        phi_1976_ = (_e273 >= _e275);
    }
    let _e278 = phi_1976_;
    if _e278 {
        let _e280 = (*ray_1)[0u];
        return select(1i, 0i, (_e280 >= 0f));
    }
    let _e284 = a[1u];
    let _e286 = a[2u];
    if (_e284 >= _e286) {
        let _e289 = (*ray_1)[1u];
        return select(3i, 2i, (_e289 >= 0f));
    }
    let _e293 = (*ray_1)[2u];
    return select(5i, 4i, (_e293 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_8: vec3<f32>;
    var st: vec2<f32>;
    var local_3: f32;
    var local_4: f32;
    var local_5: f32;
    var param_9: vec2<f32>;
    var param_10: f32;

    let _e273 = (*d_1);
    param_8 = _e273;
    let _e274 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e274;
    let _e275 = face;
    if (_e275 < 2i) {
        let _e277 = face;
        if (_e277 == 0i) {
            let _e280 = (*d_1)[2u];
            local_3 = -(_e280);
        } else {
            let _e283 = (*d_1)[2u];
            local_3 = _e283;
        }
        let _e284 = local_3;
        let _e286 = (*d_1)[1u];
        let _e290 = (*d_1)[0u];
        st = (vec2<f32>(_e284, -(_e286)) / vec2(abs(_e290)));
    } else {
        let _e294 = face;
        if (_e294 < 4i) {
            let _e297 = (*d_1)[0u];
            let _e298 = face;
            if (_e298 == 2i) {
                let _e301 = (*d_1)[2u];
                local_4 = _e301;
            } else {
                let _e303 = (*d_1)[2u];
                local_4 = -(_e303);
            }
            let _e305 = local_4;
            let _e308 = (*d_1)[1u];
            st = (vec2<f32>(_e297, _e305) / vec2(abs(_e308)));
        } else {
            let _e312 = face;
            if (_e312 == 4i) {
                let _e315 = (*d_1)[0u];
                local_5 = _e315;
            } else {
                let _e317 = (*d_1)[0u];
                local_5 = -(_e317);
            }
            let _e319 = local_5;
            let _e321 = (*d_1)[1u];
            let _e325 = (*d_1)[2u];
            st = (vec2<f32>(_e319, -(_e321)) / vec2(abs(_e325)));
        }
    }
    let _e329 = face;
    let _e332 = st;
    param_9 = ((_e332 * 0.5f) + vec2(0.5f));
    let _e336 = (*pitch_1);
    param_10 = _e336;
    let _e337 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e329), 0f) + _e337);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e272 = unnamed.localLights[0i][2u];
    c_5 = _e272;
    let _e276 = unnamed.localLights[0i][3u];
    s = _e276;
    let _e277 = c_5;
    let _e279 = (*direction)[0u];
    let _e281 = s;
    let _e283 = (*direction)[2u];
    let _e287 = (*direction)[1u];
    let _e288 = s;
    let _e290 = (*direction)[0u];
    let _e292 = c_5;
    let _e294 = (*direction)[2u];
    param_11 = vec3<f32>(((_e277 * _e279) - (_e281 * _e283)), _e287, ((_e288 * _e290) + (_e292 * _e294)));
    let _e298 = (*pitch_2);
    param_12 = _e298;
    let _e299 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e299;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e266 = (*face_1);
    let _e267 = (*layer);
    let _e272 = (*grid);
    let _e274 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e266 + vec2<f32>(0f, (6f + (8f * _e267)))) / _e272), 0f);
    return _e274.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e270 = (*roughness_2);
    row = (_e270 * 5f);
    let _e272 = (*face_2);
    let _e273 = row;
    let _e275 = (*layer_1);
    lo_1 = (_e272 + vec2<f32>(0f, (floor(_e273) + (8f * _e275))));
    let _e280 = (*face_2);
    let _e281 = row;
    let _e283 = (*layer_1);
    hi_1 = (_e280 + vec2<f32>(0f, (ceil(_e281) + (8f * _e283))));
    let _e288 = lo_1;
    let _e289 = (*grid_1);
    let _e291 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e288 / _e289), 0f);
    let _e293 = hi_1;
    let _e294 = (*grid_1);
    let _e296 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e293 / _e294), 0f);
    let _e298 = row;
    return mix(_e291.xyz, _e296.xyz, vec3(fract(_e298)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e273 = (*i_1);
    let _e278 = unnamed.reflectionData[(4i + (2i * _e273))];
    center = _e278.xyz;
    let _e280 = (*i_1);
    let _e285 = unnamed.reflectionData[(5i + (2i * _e280))];
    extents = _e285.xyz;
    let _e287 = center;
    let _e288 = extents;
    let _e290 = (*p_1);
    low = ((_e287 - _e288) - _e290);
    let _e292 = center;
    let _e293 = extents;
    let _e295 = (*p_1);
    high = ((_e292 + _e293) - _e295);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e297 = axis;
        if (_e297 < 3i) {
            let _e299 = axis;
            let _e301 = (*r)[_e299];
            if (abs(_e301) >= 0.000001f) {
                let _e304 = t;
                let _e305 = axis;
                let _e307 = low[_e305];
                let _e308 = axis;
                let _e310 = (*r)[_e308];
                let _e312 = axis;
                let _e314 = high[_e312];
                let _e315 = axis;
                let _e317 = (*r)[_e315];
                t = min(_e304, max((_e307 / _e310), (_e314 / _e317)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e321 = axis;
            axis = (_e321 + 1i);
        }
    }
    let _e323 = t;
    if (_e323 < 100000000000000000000000000000f) {
        let _e325 = (*p_1);
        let _e326 = (*r);
        let _e327 = t;
        let _e331 = center;
        local_6 = ((_e325 + (_e326 * max(_e327, 0f))) - _e331);
    } else {
        let _e333 = (*r);
        local_6 = _e333;
    }
    let _e334 = local_6;
    return _e334;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e270 = (*i_2);
    let _e275 = unnamed.reflectionData[(4i + (2i * _e270))];
    shape = _e275;
    let _e276 = (*i_2);
    let _e281 = unnamed.reflectionData[(5i + (2i * _e276))];
    size_1 = _e281;
    let _e282 = size_1;
    let _e284 = (*p_2);
    let _e285 = shape;
    inside_1 = (_e282.xyz - abs((_e284 - _e285.xyz)));
    let _e291 = inside_1[0u];
    let _e293 = inside_1[1u];
    let _e295 = inside_1[2u];
    margin = min(_e291, min(_e293, _e295));
    let _e298 = margin;
    if (_e298 <= 0f) {
        return 0f;
    }
    let _e301 = shape[3u];
    if (_e301 > 0f) {
        let _e303 = margin;
        let _e305 = shape[3u];
        local_7 = min((_e303 / _e305), 1f);
    } else {
        local_7 = 1f;
    }
    let _e308 = local_7;
    return _e308;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3622_: bool;

    phi_3622_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e267 = unnamed.reflectionData[3i][0u];
        phi_3622_ = (_e267 < 0.5f);
    }
    let _e270 = phi_3622_;
    if _e270 {
        return 1f;
    }
    let _e271 = gl_FragCoord_1;
    let _e274 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e271.xy), 0i);
    return _e274.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e265 = (*ndc_1);
    uv_3 = ((_e265.xy * 0.5f) + vec2(0.5f));
    let _e271 = uv_3[1u];
    uv_3[1u] = (1f - _e271);
    let _e274 = uv_3;
    return _e274;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_3: ptr<function, vec3<f32>>, v_1: ptr<function, vec3<f32>>, roughness_3: ptr<function, f32>) -> vec4<f32> {
    var settings: vec4<f32>;
    var history: vec4<f32>;
    var r_1: vec3<f32>;
    var reach_1: f32;
    var thickness: f32;
    var steps: i32;
    var eyeDistance: f32;
    var start: vec3<f32>;
    var last: f32;
    var found: f32;
    var k: i32;
    var f: f32;
    var t_1: f32;
    var q_1: vec3<f32>;
    var clip: vec4<f32>;
    var ndc_2: vec3<f32>;
    var d_2: f32;
    var param_13: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_3: f32;
    var param_14: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_4: vec2<f32>;
    var param_15: vec3<f32>;
    var d_4: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_16: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit_1: vec2<f32>;
    var c_6: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_17: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3030_: bool;
    var phi_3037_: bool;
    var phi_3045_: bool;
    var phi_3052_: bool;
    var phi_3156_: bool;
    var phi_3177_: bool;

    let _e318 = unnamed.reflectionData[0i];
    settings = _e318;
    let _e321 = unnamed.reflectionData[1i];
    history = _e321;
    phi_3030_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e326 = unnamed.reflectionData[3i][1u];
        phi_3030_ = (_e326 < 0.5f);
    }
    let _e329 = phi_3030_;
    phi_3037_ = _e329;
    if !(_e329) {
        let _e332 = history[2u];
        phi_3037_ = (_e332 < 0.5f);
    }
    let _e335 = phi_3037_;
    phi_3045_ = _e335;
    if !(_e335) {
        let _e337 = (*roughness_3);
        let _e339 = history[0u];
        phi_3045_ = (_e337 >= _e339);
    }
    let _e342 = phi_3045_;
    phi_3052_ = _e342;
    if !(_e342) {
        let _e345 = settings[0u];
        phi_3052_ = (_e345 <= 0f);
    }
    let _e348 = phi_3052_;
    if _e348 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e349 = (*v_1);
    let _e351 = (*n_3);
    r_1 = reflect(-(_e349), _e351);
    let _e354 = settings[1u];
    reach_1 = _e354;
    let _e356 = settings[3u];
    thickness = _e356;
    let _e358 = settings[2u];
    steps = i32(_e358);
    let _e360 = camera_1;
    let _e362 = world_1;
    eyeDistance = distance(_e360.xyz, _e362);
    let _e364 = world_1;
    let _e365 = (*n_3);
    let _e366 = eyeDistance;
    start = (_e364 + (_e365 * max(0.01f, (0.002f * _e366))));
    last = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e371 = k;
        if (_e371 <= 64i) {
            let _e373 = k;
            let _e374 = steps;
            if (_e373 > _e374) {
                break;
            }
            let _e376 = k;
            let _e378 = steps;
            f = (f32(_e376) / f32(_e378));
            let _e381 = reach_1;
            let _e382 = f;
            let _e384 = f;
            t_1 = ((_e381 * _e382) * _e384);
            let _e386 = start;
            let _e387 = r_1;
            let _e388 = t_1;
            q_1 = (_e386 + (_e387 * _e388));
            let _e393 = unnamed.reflectionMatrices[0i];
            let _e394 = q_1;
            clip = (_e393 * vec4<f32>(_e394.x, _e394.y, _e394.z, 1f));
            let _e401 = clip[3u];
            if (_e401 <= 0f) {
                break;
            }
            let _e403 = clip;
            let _e406 = clip[3u];
            ndc_2 = (_e403.xyz / vec3(_e406));
            let _e409 = ndc_2;
            let _e413 = any((abs(_e409.xy) > vec2<f32>(1f, 1f)));
            phi_3156_ = _e413;
            if !(_e413) {
                let _e416 = ndc_2[2u];
                phi_3156_ = (_e416 > 1f);
            }
            let _e419 = phi_3156_;
            if _e419 {
                break;
            }
            let _e420 = ndc_2;
            param_13 = _e420;
            let _e421 = historyUV_u0028_vf3_u003b((&param_13));
            let _e422 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e421, 0f);
            d_2 = _e422.x;
            let _e424 = d_2;
            let _e425 = (_e424 < 1f);
            phi_3177_ = _e425;
            if _e425 {
                let _e426 = d_2;
                let _e428 = ndc_2[2u];
                phi_3177_ = (_e426 < _e428);
            }
            let _e431 = phi_3177_;
            if _e431 {
                let _e434 = unnamed.reflectionMatrices[1i];
                let _e435 = ndc_2;
                let _e436 = _e435.xy;
                let _e437 = d_2;
                h_1 = (_e434 * vec4<f32>(_e436.x, _e436.y, _e437, 1f));
                let _e442 = camera_1;
                let _e444 = q_1;
                let _e446 = camera_1;
                let _e448 = h_1;
                let _e451 = h_1[3u];
                gap_1 = (distance(_e442.xyz, _e444) - distance(_e446.xyz, (_e448.xyz / vec3(_e451))));
                let _e456 = gap_1;
                let _e457 = thickness;
                let _e458 = t_1;
                let _e459 = last;
                if (_e456 < (_e457 + (_e458 - _e459))) {
                    let _e463 = t_1;
                    found = _e463;
                    break;
                }
            }
            let _e464 = t_1;
            last = _e464;
            continue;
        } else {
            break;
        }
        continuing {
            let _e465 = k;
            k = (_e465 + 1i);
        }
    }
    let _e467 = found;
    if (_e467 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e469 = last;
    lo_2 = _e469;
    let _e470 = found;
    hi_2 = _e470;
    k_1 = 0i;
    loop {
        let _e471 = k_1;
        if (_e471 < 6i) {
            let _e473 = lo_2;
            let _e474 = hi_2;
            mid = (0.5f * (_e473 + _e474));
            let _e479 = unnamed.reflectionMatrices[0i];
            let _e480 = start;
            let _e481 = r_1;
            let _e482 = mid;
            let _e484 = (_e480 + (_e481 * _e482));
            clip_1 = (_e479 * vec4<f32>(_e484.x, _e484.y, _e484.z, 1f));
            let _e490 = clip_1;
            let _e493 = clip_1[3u];
            ndc_3 = (_e490.xyz / vec3(_e493));
            let _e496 = ndc_3;
            param_14 = _e496;
            let _e497 = historyUV_u0028_vf3_u003b((&param_14));
            let _e498 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e497, 0f);
            d_3 = _e498.x;
            let _e500 = d_3;
            let _e502 = ndc_3[2u];
            if (_e500 < _e502) {
                let _e504 = mid;
                hi_2 = _e504;
            } else {
                let _e505 = mid;
                lo_2 = _e505;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e506 = k_1;
            k_1 = (_e506 + 1i);
        }
    }
    let _e510 = unnamed.reflectionMatrices[0i];
    let _e511 = start;
    let _e512 = r_1;
    let _e513 = hi_2;
    let _e515 = (_e511 + (_e512 * _e513));
    clip_2 = (_e510 * vec4<f32>(_e515.x, _e515.y, _e515.z, 1f));
    let _e521 = clip_2;
    let _e524 = clip_2[3u];
    ndc_4 = (_e521.xyz / vec3(_e524));
    let _e527 = ndc_4;
    param_15 = _e527;
    let _e528 = historyUV_u0028_vf3_u003b((&param_15));
    uv_4 = _e528;
    let _e529 = uv_4;
    let _e530 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e529, 0f);
    d_4 = _e530.x;
    let _e532 = d_4;
    if (_e532 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e536 = unnamed.reflectionMatrices[1i];
    let _e537 = ndc_4;
    let _e538 = _e537.xy;
    let _e539 = d_4;
    h_2 = (_e536 * vec4<f32>(_e538.x, _e538.y, _e539, 1f));
    let _e544 = h_2;
    let _e547 = h_2[3u];
    hit_1 = (_e544.xyz / vec3(_e547));
    let _e552 = unnamed.reflectionMatrices[2i];
    let _e553 = hit_1;
    before = (_e552 * vec4<f32>(_e553.x, _e553.y, _e553.z, 1f));
    let _e560 = before[3u];
    if (_e560 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e562 = before;
    let _e565 = before[3u];
    previous = (_e562.xyz / vec3(_e565));
    let _e568 = previous;
    if any((abs(_e568.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e573 = previous;
    param_16 = _e573;
    let _e574 = historyUV_u0028_vf3_u003b((&param_16));
    back = _e574;
    let _e575 = back;
    let _e576 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e575, 0f);
    pd = _e576.x;
    let _e578 = pd;
    if (_e578 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e582 = unnamed.reflectionMatrices[3i];
    let _e583 = previous;
    let _e584 = _e583.xy;
    let _e585 = pd;
    ph = (_e582 * vec4<f32>(_e584.x, _e584.y, _e585, 1f));
    let _e590 = thickness;
    let _e592 = camera_1;
    let _e594 = hit_1;
    tolerance = max((0.5f * _e590), (0.02f * distance(_e592.xyz, _e594)));
    let _e598 = ph;
    let _e601 = ph[3u];
    let _e604 = hit_1;
    let _e606 = tolerance;
    if (distance((_e598.xyz / vec3(_e601)), _e604) > _e606) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e608 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e608));
    let _e611 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e611));
    let _e616 = back;
    let _e617 = size_2;
    let _e620 = limit_1;
    let _e622 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e616, (vec2(0.5f) / _e617), _e620), 0f);
    c_6 = _e622.xyz;
    let _e624 = (*roughness_3);
    let _e625 = (*roughness_3);
    let _e627 = hi_2;
    let _e629 = camera_1;
    let _e631 = hit_1;
    spread = min((((_e624 * _e625) * _e627) / max(distance(_e629.xyz, _e631), 0.1f)), 0.05f);
    let _e636 = spread;
    let _e638 = size_2[1u];
    if ((_e636 * _e638) >= 1f) {
        let _e641 = spread;
        let _e643 = size_2[1u];
        let _e646 = size_2[0u];
        let _e648 = spread;
        o = vec2<f32>(((_e641 * _e643) / _e646), _e648);
        let _e650 = back;
        let _e651 = o;
        let _e653 = size_2;
        let _e656 = limit_1;
        let _e658 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e650 + _e651), (vec2(0.5f) / _e653), _e656), 0f);
        let _e660 = c_6;
        c_6 = (_e660 + _e658.xyz);
        let _e662 = back;
        let _e663 = o;
        let _e665 = size_2;
        let _e668 = limit_1;
        let _e670 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e662 - _e663), (vec2(0.5f) / _e665), _e668), 0f);
        let _e672 = c_6;
        c_6 = (_e672 + _e670.xyz);
        let _e674 = back;
        let _e676 = o[0u];
        let _e678 = o[1u];
        let _e682 = size_2;
        let _e685 = limit_1;
        let _e687 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e674 + vec2<f32>(_e676, -(_e678))), (vec2(0.5f) / _e682), _e685), 0f);
        let _e689 = c_6;
        c_6 = (_e689 + _e687.xyz);
        let _e691 = back;
        let _e693 = o[0u];
        let _e696 = o[1u];
        let _e699 = size_2;
        let _e702 = limit_1;
        let _e704 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e691 + vec2<f32>(-(_e693), _e696)), (vec2(0.5f) / _e699), _e702), 0f);
        let _e706 = c_6;
        c_6 = (_e706 + _e704.xyz);
        let _e708 = c_6;
        c_6 = (_e708 * 0.2f);
    }
    let _e711 = surfaceMode_1[1u];
    if (_e711 < 0.5f) {
        let _e713 = c_6;
        param_17 = _e713;
        let _e714 = srgbToLinear_u0028_vf3_u003b((&param_17));
        c_6 = _e714;
    }
    let _e716 = sun_1[3u];
    let _e718 = c_6;
    c_6 = (_e718 / vec3(max(_e716, 0.000001f)));
    let _e721 = uv_4;
    let _e722 = uv_4;
    let _e726 = back;
    let _e727 = back;
    edge_1 = min(min(_e721, (vec2(1f) - _e722)), min(_e726, (vec2(1f) - _e727)));
    let _e733 = edge_1[0u];
    let _e735 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e733, _e735));
    let _e738 = hi_2;
    let _e739 = reach_1;
    let _e743 = confidence;
    confidence = (_e743 * (1f - smoothstep(0.75f, 1f, (_e738 / _e739))));
    let _e746 = history[0u];
    let _e749 = history[0u];
    let _e750 = (*roughness_3);
    let _e753 = confidence;
    confidence = (_e753 * (1f - smoothstep((0.7f * _e746), _e749, _e750)));
    let _e755 = r_1;
    let _e756 = (*v_1);
    let _e760 = confidence;
    confidence = (_e760 * (1f - smoothstep(0.55f, 0.9f, dot(_e755, _e756))));
    let _e762 = c_6;
    let _e763 = max(_e762, vec3<f32>(0f, 0f, 0f));
    let _e764 = confidence;
    let _e766 = settings[0u];
    return vec4<f32>(_e763.x, _e763.y, _e763.z, (_e764 * _e766));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_4: ptr<function, f32>, ao_1: ptr<function, f32>, n_4: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_18: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: f32;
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
    var i_3: i32;
    var w: f32;
    var param_21: i32;
    var param_22: vec3<f32>;
    var scale: f32;
    var param_23: i32;
    var param_24: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: f32;
    var param_28: vec2<f32>;
    var param_29: f32;
    var param_30: f32;
    var param_31: vec2<f32>;
    var param_32: vec3<f32>;
    var param_33: f32;
    var param_34: vec2<f32>;
    var param_35: f32;
    var param_36: vec2<f32>;
    var param_37: vec3<f32>;
    var param_38: f32;
    var param_39: vec2<f32>;
    var param_40: f32;
    var param_41: f32;
    var param_42: vec2<f32>;
    var param_43: vec3<f32>;
    var param_44: f32;
    var param_45: vec2<f32>;
    var param_46: f32;
    var param_47: vec2<f32>;
    var lut: vec2<f32>;
    var param_48: vec2<f32>;
    var param_49: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_1: vec3<f32>;

    let _e329 = unnamed.localLights[0i][1u];
    intensity = _e329;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e330 = (*n_4);
    param_18 = _e330;
    let _e331 = (*v_2);
    param_19 = _e331;
    let _e332 = (*roughness_4);
    param_20 = _e332;
    let _e333 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_18), (&param_19), (&param_20));
    traced = _e333;
    let _e334 = screenOcclusion_u0028_();
    let _e335 = (*ao_1);
    (*ao_1) = (_e335 * _e334);
    let _e337 = intensity;
    if (_e337 < 0f) {
        let _e339 = (*base_2);
        let _e341 = (*metallic_1);
        ambient = ((_e339 * 0.12f) * (1f - _e341));
        let _e345 = traced[3u];
        if (_e345 > 0f) {
            let _e347 = (*n_4);
            let _e348 = (*v_2);
            nv = clamp(dot(_e347, _e348), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e351 = (*roughness_4);
            let _e352 = c0_;
            let _e354 = c1_;
            q_2 = ((_e352 * _e351) + _e354);
            let _e357 = q_2[0u];
            let _e359 = q_2[0u];
            let _e361 = nv;
            let _e366 = q_2[0u];
            let _e369 = q_2[1u];
            a004_ = ((min((_e357 * _e359), exp2((-9.28f * _e361))) * _e366) + _e369);
            let _e371 = a004_;
            let _e373 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e371) + _e373.zw);
            let _e376 = traced;
            let _e379 = traced[3u];
            let _e381 = (*base_2);
            let _e382 = (*metallic_1);
            let _e386 = ab[0u];
            let _e389 = ab[1u];
            let _e393 = (*ao_1);
            (*reflection_1) = (((_e376.xyz * _e379) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e381, vec3(_e382)) * _e386) + vec3(_e389))) * _e393);
        }
        let _e395 = ambient;
        let _e396 = (*ao_1);
        let _e398 = (*reflection_1);
        return ((_e395 * _e396) + _e398);
    }
    let _e403 = unnamed.reflectionData[2i][1u];
    layers = max(_e403, 1f);
    let _e405 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e405));
    let _e408 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e408).x) / 6f);
    let _e413 = (*v_2);
    let _e415 = (*n_4);
    r_2 = reflect(-(_e413), _e415);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e420 = unnamed.reflectionData[2i][0u];
    probes = i32(_e420);
    if NO_PROBES {
        probes = 0i;
    }
    i_3 = 0i;
    loop {
        let _e422 = i_3;
        if (_e422 < 4i) {
            let _e424 = i_3;
            let _e425 = probes;
            let _e427 = rest;
            if ((_e424 >= _e425) || (_e427 <= 0f)) {
                break;
            }
            let _e430 = i_3;
            param_21 = _e430;
            let _e431 = world_1;
            param_22 = _e431;
            let _e432 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_21), (&param_22));
            let _e433 = rest;
            w = min(_e432, _e433);
            let _e435 = w;
            if (_e435 <= 0f) {
                continue;
            }
            let _e437 = w;
            let _e438 = i_3;
            let _e444 = unnamed.reflectionData[(5i + (2i * _e438))][3u];
            scale = (_e437 * _e444);
            let _e446 = scale;
            let _e447 = i_3;
            param_23 = _e447;
            let _e448 = world_1;
            param_24 = _e448;
            let _e449 = r_2;
            param_25 = _e449;
            let _e450 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_23), (&param_24), (&param_25));
            param_26 = _e450;
            let _e451 = pitch_3;
            param_27 = _e451;
            let _e452 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_26), (&param_27));
            let _e453 = i_3;
            param_28 = _e452;
            param_29 = f32((_e453 + 1i));
            let _e456 = (*roughness_4);
            param_30 = _e456;
            let _e457 = grid_2;
            param_31 = _e457;
            let _e458 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_28), (&param_29), (&param_30), (&param_31));
            let _e460 = prefiltered;
            prefiltered = (_e460 + (_e458 * _e446));
            let _e462 = scale;
            let _e463 = (*n_4);
            param_32 = _e463;
            let _e464 = pitch_3;
            param_33 = _e464;
            let _e465 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_32), (&param_33));
            let _e466 = i_3;
            param_34 = _e465;
            param_35 = f32((_e466 + 1i));
            let _e469 = grid_2;
            param_36 = _e469;
            let _e470 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_34), (&param_35), (&param_36));
            let _e472 = irradianceOverPi;
            irradianceOverPi = (_e472 + (_e470 * _e462));
            let _e474 = w;
            let _e475 = rest;
            rest = (_e475 - _e474);
            continue;
        } else {
            break;
        }
        continuing {
            let _e477 = i_3;
            i_3 = (_e477 + 1i);
        }
    }
    let _e479 = rest;
    if (_e479 > 0f) {
        let _e481 = rest;
        let _e482 = intensity;
        let _e484 = r_2;
        param_37 = _e484;
        let _e485 = pitch_3;
        param_38 = _e485;
        let _e486 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_37), (&param_38));
        param_39 = _e486;
        param_40 = 0f;
        let _e487 = (*roughness_4);
        param_41 = _e487;
        let _e488 = grid_2;
        param_42 = _e488;
        let _e489 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_39), (&param_40), (&param_41), (&param_42));
        let _e491 = prefiltered;
        prefiltered = (_e491 + (_e489 * (_e481 * _e482)));
        let _e493 = rest;
        let _e494 = intensity;
        let _e496 = (*n_4);
        param_43 = _e496;
        let _e497 = pitch_3;
        param_44 = _e497;
        let _e498 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_43), (&param_44));
        param_45 = _e498;
        param_46 = 0f;
        let _e499 = grid_2;
        param_47 = _e499;
        let _e500 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_45), (&param_46), (&param_47));
        let _e502 = irradianceOverPi;
        irradianceOverPi = (_e502 + (_e500 * (_e493 * _e494)));
    }
    let _e504 = prefiltered;
    let _e505 = traced;
    let _e508 = traced[3u];
    prefiltered = mix(_e504, _e505.xyz, vec3(_e508));
    let _e511 = (*n_4);
    let _e512 = (*v_2);
    let _e515 = (*roughness_4);
    param_48 = vec2<f32>(clamp(dot(_e511, _e512), 0f, 1f), _e515);
    let _e517 = pitch_3;
    param_49 = _e517;
    let _e518 = innerTile_u0028_vf2_u003b_f1_u003b((&param_48), (&param_49));
    lut = _e518;
    let _e519 = lut;
    let _e521 = grid_2;
    let _e523 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e519 + vec2<f32>(0f, 7f)) / _e521), 0f);
    ab_1 = _e523.xy;
    let _e525 = (*base_2);
    let _e526 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e525, vec3(_e526));
    let _e529 = f0_;
    let _e531 = ab_1[0u];
    let _e534 = ab_1[1u];
    f_1 = ((_e529 * _e531) + vec3(_e534));
    let _e537 = (*ao_1);
    let _e538 = prefiltered;
    let _e540 = f_1;
    (*reflection_1) = ((_e538 * _e537) * _e540);
    let _e542 = (*reflection_1);
    let _e543 = (*ao_1);
    let _e544 = irradianceOverPi;
    let _e546 = (*base_2);
    let _e548 = (*metallic_1);
    let _e551 = f_1;
    return (_e542 + ((((_e544 * _e543) * _e546) * (1f - _e548)) * (vec3(1f) - _e551)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e267 = (*v_3);
    let _e268 = (*v_3);
    length2_ = dot(_e267, _e268);
    let _e270 = length2_;
    if (_e270 > 0.00000000000000000001f) {
        let _e272 = (*v_3);
        let _e273 = length2_;
        local_8 = (_e272 * inverseSqrt(_e273));
    } else {
        let _e276 = (*fallback);
        local_8 = _e276;
    }
    let _e277 = local_8;
    return _e277;
}

fn localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(slot: ptr<function, i32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile: vec2<f32>;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_50: vec3<f32>;
    var param_51: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_9: i32;
    var param_52: vec3<f32>;
    var clip_3: vec4<f32>;
    var p_3: vec3<f32>;
    var uv_5: vec2<f32>;
    var texel: vec2<f32>;
    var first: vec2<f32>;
    var origin: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_2: vec2<f32>;
    var z: f32;
    var a_1: f32;
    var b: f32;
    var c_7: f32;
    var d_5: f32;
    var phi_2133_: bool;
    var phi_2144_: bool;

    let _e294 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e294));
    let _e297 = size_3;
    tile = (_e297 / vec2<f32>(6f, 4f));
    let _e299 = (*distanceToLight);
    let _e302 = tile[0u];
    footprint = ((2f * _e299) / _e302);
    let _e304 = (*spot);
    if _e304 {
        let _e305 = (*outerCos);
        let _e306 = (*outerCos);
        let _e311 = (*outerCos);
        let _e315 = footprint;
        footprint = (_e315 * min(1f, (sqrt(max(0f, (1f - (_e305 * _e306)))) / max(0.001f, _e311))));
    }
    let _e317 = surfaceNormal_1;
    param_50 = _e317;
    param_51 = vec3<f32>(0f, 1f, 0f);
    let _e318 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_50), (&param_51));
    normal = _e318;
    let _e319 = normal;
    let _e320 = (*l);
    nl = dot(_e319, _e320);
    let _e322 = nl;
    if (_e322 < 0f) {
        let _e324 = normal;
        normal = -(_e324);
    }
    let _e326 = world_1;
    let _e327 = footprint;
    let _e328 = normal;
    let _e329 = nl;
    let _e330 = nl;
    let _e336 = (*l);
    receiver = (_e326 + (((_e328 * sqrt(max(0f, (1f - (_e329 * _e330))))) + (_e336 * 0.125f)) * _e327));
    let _e341 = (*spot);
    if _e341 {
        local_9 = 0i;
    } else {
        let _e342 = receiver;
        let _e343 = (*position);
        param_52 = (_e342 - _e343);
        let _e345 = pointFace_u0028_vf3_u003b((&param_52));
        local_9 = _e345;
    }
    let _e346 = local_9;
    face_3 = _e346;
    let _e347 = (*slot);
    let _e349 = face_3;
    let _e353 = unnamed.localMatrices[((6i * _e347) + _e349)];
    let _e354 = receiver;
    clip_3 = (_e353 * vec4<f32>(_e354.x, _e354.y, _e354.z, 1f));
    let _e361 = clip_3[3u];
    if (_e361 <= 0f) {
        return 1f;
    }
    let _e363 = clip_3;
    let _e366 = clip_3[3u];
    p_3 = (_e363.xyz / vec3(_e366));
    let _e370 = p_3[2u];
    let _e371 = (_e370 < 0f);
    phi_2133_ = _e371;
    if !(_e371) {
        let _e374 = p_3[2u];
        phi_2133_ = (_e374 > 1f);
    }
    let _e377 = phi_2133_;
    phi_2144_ = _e377;
    if !(_e377) {
        let _e379 = p_3;
        phi_2144_ = any((abs(_e379.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e385 = phi_2144_;
    if _e385 {
        return 1f;
    }
    let _e386 = p_3;
    uv_5 = ((_e386.xy * 0.5f) + vec2(0.5f));
    let _e392 = uv_5[1u];
    uv_5[1u] = (1f - _e392);
    let _e395 = uv_5;
    let _e396 = tile;
    texel = ((_e395 * _e396) - vec2(0.5f));
    let _e400 = texel;
    first = (floor(_e400) + vec2(0.5f));
    let _e404 = tile;
    let _e405 = face_3;
    let _e407 = (*slot);
    origin = (_e404 * vec2<f32>(f32(_e405), f32(_e407)));
    let _e411 = origin;
    let _e412 = first;
    let _e413 = tile;
    let _e418 = size_3;
    lo_3 = ((_e411 + clamp(_e412, vec2<f32>(0.5f, 0.5f), (_e413 - vec2(0.5f)))) / _e418);
    let _e420 = origin;
    let _e421 = first;
    let _e424 = tile;
    let _e429 = size_3;
    hi_3 = ((_e420 + clamp((_e421 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e424 - vec2(0.5f)))) / _e429);
    let _e431 = texel;
    f_2 = fract(_e431);
    let _e434 = p_3[2u];
    z = (_e434 - 0.0000005f);
    let _e436 = z;
    let _e437 = lo_3;
    let _e438 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e437, 0f);
    a_1 = step(_e436, _e438.x);
    let _e441 = z;
    let _e443 = hi_3[0u];
    let _e445 = lo_3[1u];
    let _e447 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e443, _e445), 0f);
    b = step(_e441, _e447.x);
    let _e450 = z;
    let _e452 = lo_3[0u];
    let _e454 = hi_3[1u];
    let _e456 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e452, _e454), 0f);
    c_7 = step(_e450, _e456.x);
    let _e459 = z;
    let _e460 = hi_3;
    let _e461 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e460, 0f);
    d_5 = step(_e459, _e461.x);
    let _e464 = a_1;
    let _e465 = b;
    let _e467 = f_2[0u];
    let _e469 = c_7;
    let _e470 = d_5;
    let _e472 = f_2[0u];
    let _e475 = f_2[1u];
    return mix(mix(_e464, _e465, _e467), mix(_e469, _e470, _e472), _e475);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e264 = (*index);
    let _e266 = (*index);
    let _e270 = textureLoad(localLightDataTexture, vec2<i32>((_e264 & 255i), (_e266 >> u32(8i))), 0i);
    return _e270;
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_5: ptr<function, f32>, n_5: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var nl_1: f32;
    var nv_1: f32;
    var nh: f32;
    var vh: f32;
    var alpha: f32;
    var a2_: f32;
    var f_3: f32;
    var distribution: f32;
    var smith: f32;
    var specular: f32;
    var local_10: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e286 = (*v_4);
    let _e287 = (*l_1);
    param_53 = (_e286 + _e287);
    let _e289 = (*n_5);
    param_54 = _e289;
    let _e290 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_53), (&param_54));
    h_3 = _e290;
    let _e291 = (*n_5);
    let _e292 = (*l_1);
    nl_1 = clamp(dot(_e291, _e292), 0f, 1f);
    let _e295 = (*n_5);
    let _e296 = (*v_4);
    nv_1 = clamp(dot(_e295, _e296), 0f, 1f);
    let _e299 = (*n_5);
    let _e300 = h_3;
    nh = clamp(dot(_e299, _e300), 0f, 1f);
    let _e303 = (*v_4);
    let _e304 = h_3;
    vh = clamp(dot(_e303, _e304), 0f, 1f);
    let _e307 = (*roughness_5);
    let _e308 = (*roughness_5);
    alpha = (_e307 * _e308);
    let _e310 = alpha;
    let _e311 = alpha;
    a2_ = (_e310 * _e311);
    let _e313 = nh;
    let _e314 = nh;
    let _e317 = a2_;
    let _e318 = nh;
    let _e320 = nh;
    f_3 = ((1f - (_e313 * _e314)) + ((_e317 * _e318) * _e320));
    let _e323 = a2_;
    let _e324 = f_3;
    let _e326 = f_3;
    distribution = (_e323 / ((3.1415927f * _e324) * _e326));
    let _e329 = nl_1;
    let _e330 = nv_1;
    let _e331 = nv_1;
    let _e333 = a2_;
    let _e336 = a2_;
    let _e340 = nv_1;
    let _e341 = nl_1;
    let _e342 = nl_1;
    let _e344 = a2_;
    let _e347 = a2_;
    smith = ((_e329 * sqrt((((_e330 * _e331) * (1f - _e333)) + _e336))) + (_e340 * sqrt((((_e341 * _e342) * (1f - _e344)) + _e347))));
    let _e352 = smith;
    if (_e352 > 0f) {
        let _e354 = distribution;
        let _e355 = smith;
        local_10 = (_e354 * (0.5f / _e355));
    } else {
        local_10 = 0f;
    }
    let _e358 = local_10;
    specular = _e358;
    let _e359 = vh;
    schlick = pow((1f - _e359), 5f);
    let _e362 = (*base_3);
    let _e365 = specular;
    let _e367 = schlick;
    dielectric = mix((_e362 / vec3(3.1415927f)), vec3(_e365), vec3((0.04f + (0.96f * _e367))));
    let _e372 = (*base_3);
    let _e373 = schlick;
    let _e376 = specular;
    metal = (mix(_e372, vec3<f32>(1f, 1f, 1f), vec3(_e373)) * _e376);
    let _e378 = nl_1;
    let _e380 = dielectric;
    let _e381 = metal;
    let _e382 = (*metallic_2);
    return (mix(_e380, _e381, vec3(_e382)) * (3.1415927f * _e378));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b(p_4: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>) -> f32 {
    var reach_2: f32;
    var start_1: vec3<f32>;
    var k_2: i32;
    var q_3: vec3<f32>;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var d_6: f32;
    var hit_2: vec4<f32>;
    var gap_2: f32;
    var phi_983_: bool;
    var phi_1048_: bool;
    var phi_1055_: bool;

    let _e278 = unnamed.cascadeSettings[2u];
    reach_2 = _e278;
    let _e279 = reach_2;
    let _e281 = (NO_CONTACT_SHADOWS || (_e279 <= 0f));
    phi_983_ = _e281;
    if !(_e281) {
        let _e283 = (*n_6);
        let _e284 = (*l_2);
        phi_983_ = (dot(_e283, _e284) <= 0f);
    }
    let _e288 = phi_983_;
    if _e288 {
        return 1f;
    }
    let _e289 = (*p_4);
    let _e290 = (*n_6);
    let _e291 = reach_2;
    start_1 = (_e289 + (_e290 * (0.02f * _e291)));
    k_2 = 1i;
    loop {
        let _e295 = k_2;
        if (_e295 <= 8i) {
            let _e297 = start_1;
            let _e298 = (*l_2);
            let _e299 = reach_2;
            let _e300 = k_2;
            q_3 = (_e297 + (_e298 * ((_e299 * f32(_e300)) / 8f)));
            let _e307 = unnamed.cameraViewProjection;
            let _e308 = q_3;
            clip_4 = (_e307 * vec4<f32>(_e308.x, _e308.y, _e308.z, 1f));
            let _e315 = clip_4[3u];
            if (_e315 <= 0f) {
                break;
            }
            let _e317 = clip_4;
            let _e320 = clip_4[3u];
            ndc_5 = (_e317.xyz / vec3(_e320));
            let _e323 = ndc_5;
            let _e327 = any((abs(_e323.xy) > vec2<f32>(1f, 1f)));
            phi_1048_ = _e327;
            if !(_e327) {
                let _e330 = ndc_5[2u];
                phi_1048_ = (_e330 < 0f);
            }
            let _e333 = phi_1048_;
            phi_1055_ = _e333;
            if !(_e333) {
                let _e336 = ndc_5[2u];
                phi_1055_ = (_e336 > 1f);
            }
            let _e339 = phi_1055_;
            if _e339 {
                break;
            }
            let _e340 = ndc_5;
            uv_6 = ((_e340.xy * 0.5f) + vec2(0.5f));
            let _e346 = uv_6[1u];
            uv_6[1u] = (1f - _e346);
            let _e349 = uv_6;
            let _e350 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e349, 0f);
            d_6 = _e350.x;
            let _e352 = d_6;
            let _e354 = ndc_5[2u];
            if (_e352 >= _e354) {
                continue;
            }
            let _e357 = unnamed.cameraInverse;
            let _e358 = ndc_5;
            let _e359 = _e358.xy;
            let _e360 = d_6;
            hit_2 = (_e357 * vec4<f32>(_e359.x, _e359.y, _e360, 1f));
            let _e366 = hit_2[3u];
            let _e367 = hit_2;
            let _e370 = (_e367.xyz / vec3(_e366));
            hit_2[0u] = _e370.x;
            hit_2[1u] = _e370.y;
            hit_2[2u] = _e370.z;
            let _e377 = camera_1;
            let _e379 = q_3;
            let _e381 = camera_1;
            let _e383 = hit_2;
            gap_2 = (distance(_e377.xyz, _e379) - distance(_e381.xyz, _e383.xyz));
            let _e387 = gap_2;
            let _e388 = reach_2;
            let _e391 = gap_2;
            let _e392 = reach_2;
            if ((_e387 > (0.01f * _e388)) && (_e391 < _e392)) {
                let _e395 = k_2;
                return (f32((_e395 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e399 = k_2;
            k_2 = (_e399 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_4: ptr<function, i32>, p_5: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_1: f32;
    var count_1: f32;
    var size_4: f32;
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
    var local_11: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_5: f32;
    var k_3: i32;
    var offset: vec2<f32>;
    var indexable: array<vec2<f32>, 12>;
    var q_4: vec2<f32>;
    var plane: f32;

    let _e292 = (*i_4);
    let _e295 = unnamed.cascadeTexels[_e292];
    texel_1 = _e295;
    let _e298 = unnamed.cascadeView[3u];
    count_1 = _e298;
    let _e299 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e299).y);
    let _e305 = unnamed.cascadeSettings[1u];
    let _e306 = texel_1;
    let _e307 = size_4;
    let _e310 = size_4;
    radius = max((_e305 / (_e306 * _e307)), (1.5f / _e310));
    let _e313 = (*i_4);
    let _e316 = unnamed.cascadeMatrices[_e313];
    m = _e316;
    let _e317 = m;
    let _e318 = (*p_5);
    let _e319 = (*n_7);
    let _e320 = texel_1;
    let _e323 = (_e318 + (_e319 * (1.4f * _e320)));
    c_8 = (_e317 * vec4<f32>(_e323.x, _e323.y, _e323.z, 1f));
    let _e329 = m;
    let _e330 = (*dpdx_);
    ex = (_e329 * vec4<f32>(_e330.x, _e330.y, _e330.z, 0f)).xyz;
    let _e337 = m;
    let _e338 = (*dpdy_);
    ey = (_e337 * vec4<f32>(_e338.x, _e338.y, _e338.z, 0f)).xyz;
    let _e345 = ex;
    ux = (_e345.xy * 0.5f);
    let _e348 = ey;
    uy = (_e348.xy * 0.5f);
    let _e351 = c_8;
    uv_7 = ((_e351.xy * 0.5f) + vec2(0.5f));
    let _e357 = uv_7[1u];
    uv_7[1u] = (1f - _e357);
    let _e361 = ux[1u];
    ux[1u] = -(_e361);
    let _e365 = uy[1u];
    uy[1u] = -(_e365);
    let _e369 = ux[0u];
    let _e371 = uy[1u];
    let _e374 = ux[1u];
    let _e376 = uy[0u];
    det = ((_e369 * _e371) - (_e374 * _e376));
    let _e379 = det;
    if (abs(_e379) > 0.00000000000001f) {
        let _e383 = ex[2u];
        let _e385 = uy[1u];
        let _e388 = ey[2u];
        let _e390 = ux[1u];
        let _e394 = ey[2u];
        let _e396 = ux[0u];
        let _e399 = ex[2u];
        let _e401 = uy[0u];
        let _e405 = det;
        local_11 = (vec2<f32>(((_e383 * _e385) - (_e388 * _e390)), ((_e394 * _e396) - (_e399 * _e401))) / vec2(_e405));
    } else {
        local_11 = vec2<f32>(0f, 0f);
    }
    let _e408 = local_11;
    slope = _e408;
    let _e409 = radius;
    let _e411 = texel_1;
    let _e413 = size_4;
    let _e415 = (*i_4);
    let _e418 = unnamed.cascadeDepths[_e415];
    limit_2 = ((((4f * _e409) * _e411) * _e413) / _e418);
    let _e421 = c_8[2u];
    let _e422 = texel_1;
    let _e424 = (*i_4);
    let _e427 = unnamed.cascadeDepths[_e424];
    let _e430 = slope;
    let _e432 = size_4;
    let _e434 = limit_2;
    z_1 = ((_e421 - ((0.6f * _e422) / _e427)) - min((length(_e430) / _e432), _e434));
    let _e437 = size_4;
    lo_4 = vec2((0.5f / _e437));
    let _e440 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e440);
    v_5 = 0f;
    k_3 = 0i;
    loop {
        let _e442 = k_3;
        if (_e442 < 12i) {
            let _e444 = k_3;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e446 = indexable[_e444];
            let _e447 = radius;
            offset = (_e446 * _e447);
            let _e449 = uv_7;
            let _e450 = offset;
            let _e452 = lo_4;
            let _e453 = hi_4;
            q_4 = clamp((_e449 + _e450), _e452, _e453);
            let _e455 = z_1;
            let _e456 = slope;
            let _e457 = offset;
            let _e459 = limit_2;
            let _e461 = limit_2;
            plane = (_e455 + clamp(dot(_e456, _e457), -(_e459), _e461));
            let _e464 = plane;
            let _e465 = (*i_4);
            let _e468 = q_4[0u];
            let _e470 = count_1;
            let _e473 = q_4[1u];
            let _e475 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e465) + _e468) / _e470), _e473), 0f);
            let _e478 = v_5;
            v_5 = (_e478 + step(_e464, _e475.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e480 = k_3;
            k_3 = (_e480 + 1i);
        }
    }
    let _e482 = v_5;
    return (_e482 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_6: ptr<function, vec3<f32>>, n_8: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_2: i32;
    var previous_1: f32;
    var i_5: i32;
    var split: f32;
    var v_6: f32;
    var param_55: i32;
    var param_56: vec3<f32>;
    var param_57: vec3<f32>;
    var param_58: vec3<f32>;
    var param_59: vec3<f32>;
    var band: f32;
    var f_4: f32;
    var local_12: f32;
    var local_13: f32;
    var param_60: i32;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;

    let _e287 = (*p_6);
    let _e288 = camera_1;
    let _e292 = unnamed.cascadeView;
    depth = dot((_e287 - _e288.xyz), _e292.xyz);
    let _e297 = unnamed.cascadeView[3u];
    count_2 = i32(_e297);
    let _e301 = unnamed.cascadeSettings[3u];
    previous_1 = _e301;
    i_5 = 0i;
    loop {
        let _e302 = i_5;
        if (_e302 < 4i) {
            let _e304 = i_5;
            let _e305 = count_2;
            if (_e304 >= _e305) {
                break;
            }
            let _e307 = i_5;
            let _e310 = unnamed.cascadeSplits[_e307];
            split = _e310;
            let _e311 = depth;
            let _e312 = split;
            if (_e311 <= _e312) {
                let _e314 = i_5;
                param_55 = _e314;
                let _e315 = (*p_6);
                param_56 = _e315;
                let _e316 = (*n_8);
                param_57 = _e316;
                let _e317 = (*dpdx_1);
                param_58 = _e317;
                let _e318 = (*dpdy_1);
                param_59 = _e318;
                let _e319 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58), (&param_59));
                v_6 = _e319;
                let _e320 = split;
                let _e321 = previous_1;
                let _e325 = unnamed.cascadeSettings[0u];
                band = ((_e320 - _e321) * _e325);
                let _e327 = band;
                if (_e327 > 0f) {
                    let _e329 = split;
                    let _e330 = band;
                    let _e332 = split;
                    let _e333 = depth;
                    local_12 = smoothstep((_e329 - _e330), _e332, _e333);
                } else {
                    local_12 = 0f;
                }
                let _e335 = local_12;
                f_4 = _e335;
                let _e336 = f_4;
                if (_e336 > 0f) {
                    let _e338 = v_6;
                    let _e339 = i_5;
                    let _e341 = count_2;
                    if ((_e339 + 1i) < _e341) {
                        let _e343 = i_5;
                        param_60 = (_e343 + 1i);
                        let _e345 = (*p_6);
                        param_61 = _e345;
                        let _e346 = (*n_8);
                        param_62 = _e346;
                        let _e347 = (*dpdx_1);
                        param_63 = _e347;
                        let _e348 = (*dpdy_1);
                        param_64 = _e348;
                        let _e349 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_60), (&param_61), (&param_62), (&param_63), (&param_64));
                        local_13 = _e349;
                    } else {
                        local_13 = 1f;
                    }
                    let _e350 = local_13;
                    let _e351 = f_4;
                    v_6 = mix(_e338, _e350, _e351);
                }
                let _e353 = v_6;
                return _e353;
            }
            let _e354 = split;
            previous_1 = _e354;
            continue;
        } else {
            break;
        }
        continuing {
            let _e355 = i_5;
            i_5 = (_e355 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade: f32;
    var d_7: vec2<f32>;
    var z_2: f32;
    var v_7: f32;
    var a_2: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_458_: bool;
    var phi_465_: bool;

    let _e271 = (*p_7);
    let _e273 = (*p_7);
    edge_2 = min(_e271.xy, (vec2(1f) - _e273.xy));
    let _e279 = edge_2[0u];
    let _e281 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e279, _e281));
    let _e284 = fade;
    let _e285 = (_e284 == 0f);
    phi_458_ = _e285;
    if !(_e285) {
        let _e288 = (*p_7)[2u];
        phi_458_ = (_e288 < 0f);
    }
    let _e291 = phi_458_;
    phi_465_ = _e291;
    if !(_e291) {
        let _e294 = (*p_7)[2u];
        phi_465_ = (_e294 > 1f);
    }
    let _e297 = phi_465_;
    if _e297 {
        return 1f;
    }
    let _e298 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e298)));
    let _e304 = (*p_7)[2u];
    z_2 = (_e304 - 0.00024f);
    let _e306 = z_2;
    let _e307 = (*p_7);
    let _e309 = textureSample(shadowMapTexture, shadowMapSampler, _e307.xy);
    v_7 = step(_e306, _e309.x);
    let _e312 = d_7;
    a_2 = (_e312 * vec2<f32>(0.53f, 1.23f));
    let _e314 = d_7;
    b_1 = (_e314 * vec2<f32>(1.23f, -0.53f));
    let _e316 = z_2;
    let _e317 = (*p_7);
    let _e319 = a_2;
    let _e321 = textureSample(shadowMapTexture, shadowMapSampler, (_e317.xy + _e319));
    let _e324 = z_2;
    let _e325 = (*p_7);
    let _e327 = a_2;
    let _e329 = textureSample(shadowMapTexture, shadowMapSampler, (_e325.xy - _e327));
    let _e333 = v_7;
    v_7 = (_e333 + (step(_e316, _e321.x) + step(_e324, _e329.x)));
    let _e335 = z_2;
    let _e336 = (*p_7);
    let _e338 = b_1;
    let _e340 = textureSample(shadowMapTexture, shadowMapSampler, (_e336.xy + _e338));
    let _e343 = z_2;
    let _e344 = (*p_7);
    let _e346 = b_1;
    let _e348 = textureSample(shadowMapTexture, shadowMapSampler, (_e344.xy - _e346));
    let _e352 = v_7;
    v_7 = (_e352 + (step(_e335, _e340.x) + step(_e343, _e348.x)));
    let _e354 = v_7;
    let _e356 = fade;
    return mix(1f, (_e354 * 0.2f), _e356);
}

fn hash21_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    var a_3: vec3<f32>;

    let _e265 = (*p_8);
    a_3 = fract((_e265.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e269 = a_3;
    let _e270 = a_3;
    let _e275 = a_3;
    a_3 = (_e275 + vec3(dot(_e269, (_e270.yzx + vec3(33.33f)))));
    let _e279 = a_3[0u];
    let _e281 = a_3[1u];
    let _e284 = a_3[2u];
    return fract(((_e279 + _e281) * _e284));
}

fn noise2_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_65: vec2<f32>;
    var param_66: vec2<f32>;
    var param_67: vec2<f32>;
    var param_68: vec2<f32>;

    let _e270 = (*p_9);
    q_5 = floor(_e270);
    let _e272 = (*p_9);
    f_5 = fract(_e272);
    let _e274 = f_5;
    let _e275 = f_5;
    let _e277 = f_5;
    f_5 = ((_e274 * _e275) * (vec2(3f) - (_e277 * 2f)));
    let _e282 = q_5;
    param_65 = _e282;
    let _e283 = hash21_u0028_vf2_u003b((&param_65));
    let _e284 = q_5;
    param_66 = (_e284 + vec2<f32>(1f, 0f));
    let _e286 = hash21_u0028_vf2_u003b((&param_66));
    let _e288 = f_5[0u];
    let _e290 = q_5;
    param_67 = (_e290 + vec2<f32>(0f, 1f));
    let _e292 = hash21_u0028_vf2_u003b((&param_67));
    let _e293 = q_5;
    param_68 = (_e293 + vec2<f32>(1f, 1f));
    let _e295 = hash21_u0028_vf2_u003b((&param_68));
    let _e297 = f_5[0u];
    let _e300 = f_5[1u];
    return mix(mix(_e283, _e286, _e288), mix(_e292, _e295, _e297), _e300);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_10: vec2<f32>;
    var n_9: f32;
    var param_69: vec2<f32>;
    var param_70: vec2<f32>;
    var param_71: vec2<f32>;

    let _e272 = (*xz);
    let _e273 = (*motion);
    let _e275 = (*time);
    let _e279 = (*motion)[2u];
    p_10 = ((_e272 - (_e273.xy * _e275)) / vec2(_e279));
    let _e282 = p_10;
    param_69 = _e282;
    let _e283 = noise2_u0028_vf2_u003b((&param_69));
    let _e285 = p_10;
    param_70 = ((_e285 * 2.03f) + vec2(7.1f));
    let _e289 = noise2_u0028_vf2_u003b((&param_70));
    let _e292 = p_10;
    param_71 = ((_e292 * 4.11f) + vec2(2.3f));
    let _e296 = noise2_u0028_vf2_u003b((&param_71));
    n_9 = (((0.5f * _e283) + (0.3f * _e289)) + (0.2f * _e296));
    let _e300 = (*layer_2)[2u];
    let _e304 = (*layer_2)[2u];
    let _e307 = n_9;
    return smoothstep(((1f - _e300) - 0.12f), ((1f - _e304) + 0.12f), _e307);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_72: vec2<f32>;
    var param_73: f32;
    var param_74: vec4<f32>;
    var param_75: vec4<f32>;
    var phi_1280_: bool;
    var phi_1287_: bool;
    var phi_1294_: bool;

    phi_1280_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e276 = (*layer_3)[1u];
        phi_1280_ = (_e276 <= 0f);
    }
    let _e279 = phi_1280_;
    phi_1287_ = _e279;
    if !(_e279) {
        let _e282 = (*motion_1)[3u];
        phi_1287_ = (_e282 <= 0f);
    }
    let _e285 = phi_1287_;
    phi_1294_ = _e285;
    if !(_e285) {
        let _e288 = (*l_3)[1u];
        phi_1294_ = (_e288 <= 0.01f);
    }
    let _e291 = phi_1294_;
    if _e291 {
        return 1f;
    }
    let _e293 = (*layer_3)[0u];
    let _e295 = (*layer_3)[1u];
    let _e299 = (*p_11)[1u];
    let _e302 = (*l_3)[1u];
    t_2 = (((_e293 + (0.5f * _e295)) - _e299) / _e302);
    let _e304 = t_2;
    if (_e304 <= 0f) {
        return 1f;
    }
    let _e306 = (*p_11);
    let _e308 = (*l_3);
    let _e310 = t_2;
    param_72 = (_e306.xz + (_e308.xz * _e310));
    let _e313 = (*time_1);
    param_73 = _e313;
    let _e314 = (*layer_3);
    param_74 = _e314;
    let _e315 = (*motion_1);
    param_75 = _e315;
    let _e316 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_72), (&param_73), (&param_74), (&param_75));
    let _e318 = (*layer_3)[3u];
    let _e321 = (*layer_3)[1u];
    let _e325 = (*l_3)[1u];
    depth_1 = ((((_e316 * _e318) * _e321) * 0.6f) / _e325);
    let _e327 = depth_1;
    let _e331 = (*motion_1)[3u];
    return mix(1f, exp(-(_e327)), _e331);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b(n_10: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
    var clouds: f32;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: f32;
    var param_79: vec4<f32>;
    var param_80: vec4<f32>;
    var param_81: vec3<f32>;
    var l_4: vec3<f32>;
    var b_2: vec3<f32>;
    var local_14: vec3<f32>;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var phi_1377_: bool;

    let _e283 = sun_1;
    let _e286 = world_1;
    param_76 = _e286;
    param_77 = normalize(_e283.xyz);
    let _e288 = camera_1[3u];
    param_78 = _e288;
    let _e290 = unnamed.cloudLayer;
    param_79 = _e290;
    let _e292 = unnamed.cloudMotion;
    param_80 = _e292;
    let _e293 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_76), (&param_77), (&param_78), (&param_79), (&param_80));
    clouds = _e293;
    phi_1377_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e297 = unnamed.cascadeView[3u];
        phi_1377_ = (_e297 < 0.5f);
    }
    let _e300 = phi_1377_;
    if _e300 {
        let _e301 = shadowCoord_1;
        param_81 = _e301;
        let _e302 = visibility_u0028_vf3_u003b((&param_81));
        let _e303 = clouds;
        return (_e302 * _e303);
    }
    let _e305 = sun_1;
    l_4 = normalize(_e305.xyz);
    let _e308 = (*n_10);
    let _e309 = l_4;
    if (dot(_e308, _e309) < 0f) {
        let _e312 = (*n_10);
        local_14 = -(_e312);
    } else {
        let _e314 = (*n_10);
        local_14 = _e314;
    }
    let _e315 = local_14;
    b_2 = _e315;
    let _e316 = world_1;
    param_82 = _e316;
    let _e317 = b_2;
    param_83 = _e317;
    let _e318 = (*dpdx_2);
    param_84 = _e318;
    let _e319 = (*dpdy_2);
    param_85 = _e319;
    let _e320 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85));
    let _e321 = world_1;
    param_86 = _e321;
    let _e322 = b_2;
    param_87 = _e322;
    let _e323 = l_4;
    param_88 = _e323;
    let _e324 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_86), (&param_87), (&param_88));
    let _e326 = clouds;
    return ((_e320 * _e324) * _e326);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_12: vec2<f32>;
    var cell: vec2<f32>;
    var seed: f32;
    var param_89: vec2<f32>;
    var center_1: vec2<f32>;
    var param_90: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_15: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e279 = layer_4;
        if (_e279 < 2i) {
            let _e281 = (*xz_1);
            let _e283 = layer_4;
            let _e286 = layer_4;
            p_12 = ((_e281 * 3.1f) + vec2<f32>((f32(_e283) * 17.3f), (f32(_e286) * 7.9f)));
            let _e291 = p_12;
            cell = floor(_e291);
            let _e293 = cell;
            let _e294 = layer_4;
            param_89 = (_e293 + vec2((f32(_e294) * 31f)));
            let _e299 = hash21_u0028_vf2_u003b((&param_89));
            seed = _e299;
            let _e300 = cell;
            let _e303 = seed;
            let _e304 = cell;
            param_90 = (_e304 + vec2(5.7f));
            let _e307 = hash21_u0028_vf2_u003b((&param_90));
            center_1 = ((_e300 + vec2(0.25f)) + (vec2<f32>(_e303, _e307) * 0.5f));
            let _e311 = (*time_2);
            let _e313 = seed;
            age = fract(((_e311 * 1.1f) + (_e313 * 7.3f)));
            let _e317 = p_12;
            let _e318 = center_1;
            d_8 = (_e317 - _e318);
            let _e320 = d_8;
            r_3 = length(_e320);
            let _e322 = r_3;
            let _e323 = age;
            ring = (_e322 - (_e323 * 0.45f));
            let _e326 = ring;
            let _e329 = ring;
            let _e331 = ring;
            let _e336 = age;
            wave = ((sin((_e326 * 42f)) * exp(((-(_e329) * _e331) * 160f))) * (1f - _e336));
            let _e339 = r_3;
            if (_e339 > 0.0001f) {
                let _e341 = d_8;
                let _e342 = r_3;
                let _e345 = wave;
                local_15 = ((_e341 / vec2(_e342)) * _e345);
            } else {
                local_15 = vec2<f32>(0f, 0f);
            }
            let _e347 = local_15;
            let _e348 = slope_1;
            slope_1 = (_e348 + _e347);
            continue;
        } else {
            break;
        }
        continuing {
            let _e350 = layer_4;
            layer_4 = (_e350 + 1i);
        }
    }
    let _e352 = slope_1;
    return (_e352 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_91: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_92: vec2<f32>;
    var param_93: vec2<f32>;
    var param_94: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_16: vec2<f32>;
    var param_95: vec2<f32>;
    var param_96: f32;
    var lying: f32;
    var param_97: vec2<f32>;

    let _e289 = world_1;
    param_91 = _e289;
    let _e290 = shelterCover_u0028_vf3_u003b((&param_91));
    cover_1 = _e290;
    let _e294 = unnamed.weatherData[0i][0u];
    let _e298 = unnamed.weatherData[1i][0u];
    let _e299 = cover_1;
    wet = mix(_e294, _e298, _e299);
    let _e304 = unnamed.weatherData[0i][2u];
    let _e308 = unnamed.weatherData[1i][1u];
    let _e309 = cover_1;
    snow = mix(_e304, _e308, _e309);
    let _e314 = unnamed.weatherData[0i][1u];
    let _e315 = cover_1;
    puddles = (_e314 * (1f - _e315));
    let _e321 = unnamed.weatherData[0i][3u];
    let _e322 = cover_1;
    rain = (_e321 * (1f - _e322));
    let _e326 = (*geometric)[1u];
    up = clamp(_e326, 0f, 1f);
    let _e328 = world_1;
    let _e333 = unnamed.weatherData[2i][3u];
    xz_2 = (_e328.xz / vec2(max(_e333, 0.001f)));
    let _e337 = xz_2;
    param_92 = _e337;
    let _e338 = noise2_u0028_vf2_u003b((&param_92));
    let _e340 = xz_2;
    param_93 = ((_e340 * 2.7f) + vec2(3.1f));
    let _e344 = noise2_u0028_vf2_u003b((&param_93));
    let _e347 = xz_2;
    param_94 = ((_e347 * 7.3f) + vec2(1.7f));
    let _e351 = noise2_u0028_vf2_u003b((&param_94));
    pattern = (((0.62f * _e338) + (0.26f * _e344)) + (0.12f * _e351));
    let _e354 = wet;
    if (_e354 > 0f) {
        let _e356 = wet;
        let _e357 = up;
        let _e361 = pattern;
        w_1 = ((_e356 * (0.45f + (0.55f * _e357))) * (0.85f + (0.3f * _e361)));
        let _e365 = w_1;
        w_1 = clamp(_e365, 0f, 1f);
        let _e367 = w_1;
        let _e369 = (*metallic_3);
        let _e373 = (*base_4);
        (*base_4) = (_e373 * (1f - ((0.5f * _e367) * (1f - _e369))));
        let _e375 = (*roughness_6);
        let _e376 = (*roughness_6);
        let _e378 = w_1;
        (*roughness_6) = mix(_e375, min(_e376, 0.12f), _e378);
    }
    let _e380 = puddles;
    let _e382 = up;
    if ((_e380 > 0f) && (_e382 > 0.9f)) {
        let _e385 = puddles;
        let _e388 = puddles;
        let _e391 = pattern;
        let _e394 = up;
        water = (smoothstep(((1f - _e385) - 0.04f), ((1f - _e388) + 0.04f), (1f - _e391)) * smoothstep(0.9f, 0.97f, _e394));
        let _e397 = water;
        let _e399 = (*metallic_3);
        let _e403 = (*base_4);
        (*base_4) = (_e403 * (1f - ((0.35f * _e397) * (1f - _e399))));
        let _e405 = (*metallic_3);
        let _e406 = water;
        (*metallic_3) = mix(_e405, 0f, _e406);
        let _e408 = (*roughness_6);
        let _e409 = water;
        (*roughness_6) = mix(_e408, 0.02f, _e409);
        let _e411 = (*ao_2);
        let _e412 = water;
        (*ao_2) = mix(_e411, 1f, _e412);
        let _e414 = rain;
        if (_e414 > 0f) {
            let _e416 = rain;
            let _e417 = world_1;
            param_95 = _e417.xz;
            let _e420 = camera_1[3u];
            param_96 = _e420;
            let _e421 = ripples_u0028_vf2_u003b_f1_u003b((&param_95), (&param_96));
            local_16 = (_e421 * _e416);
        } else {
            local_16 = vec2<f32>(0f, 0f);
        }
        let _e423 = local_16;
        slope_2 = _e423;
        let _e424 = (*n_11);
        let _e426 = slope_2[0u];
        let _e429 = slope_2[1u];
        let _e433 = water;
        (*n_11) = normalize(mix(_e424, normalize(vec3<f32>(-(_e426), 1f, -(_e429))), vec3(_e433)));
    }
    let _e437 = snow;
    if (_e437 > 0f) {
        let _e439 = up;
        let _e441 = snow;
        let _e444 = snow;
        let _e447 = pattern;
        let _e450 = world_1;
        param_97 = (_e450.xz * 9.1f);
        let _e453 = noise2_u0028_vf2_u003b((&param_97));
        lying = (smoothstep(0.35f, 0.8f, _e439) * smoothstep(((1f - _e441) - 0.1f), ((1f - _e444) + 0.1f), ((1f - (0.5f * _e447)) - (0.5f * _e453))));
        let _e458 = (*base_4);
        let _e459 = lying;
        (*base_4) = mix(_e458, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e459));
        let _e462 = (*metallic_3);
        let _e463 = lying;
        (*metallic_3) = mix(_e462, 0f, _e463);
        let _e465 = (*roughness_6);
        let _e466 = lying;
        (*roughness_6) = mix(_e465, 0.7f, _e466);
        let _e468 = (*ao_2);
        let _e469 = lying;
        (*ao_2) = mix(_e468, 1f, _e469);
        let _e471 = (*n_11);
        let _e472 = (*geometric);
        let _e473 = lying;
        (*n_11) = normalize(mix(_e471, _e472, vec3(_e473)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e263 = gl_FrontFacing_1;
    let _e265 = mapRegion_1[3u];
    return (_e263 == ((i32(_e265) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_17: vec2<f32>;

    let _e266 = mapRegion_1[1u];
    let _e268 = (*bit);
    if ((i32(_e266) & _e268) != 0i) {
        let _e271 = coord_1;
        local_17 = _e271.zw;
    } else {
        let _e273 = coord_1;
        local_17 = _e273.xy;
    }
    let _e275 = local_17;
    return _e275;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e265 = mapRegion_1[0u];
    let _e267 = (*bit_1);
    return ((i32(_e265) & _e267) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_98: i32;
    var param_99: i32;
    var flags: i32;
    var mode: i32;
    var phi_330_: bool;
    var phi_344_: bool;

    let _e268 = baseFactor_1;
    let _e269 = albedo_1;
    base_5 = (_e268 * _e269);
    param_98 = 1i;
    let _e271 = hasMap_u0028_i1_u003b((&param_98));
    if _e271 {
        param_99 = 1i;
        let _e272 = mapUV_u0028_i1_u003b((&param_99));
        let _e273 = textureSample(baseMapTexture, baseMapSampler, _e272);
        let _e274 = base_5;
        base_5 = (_e274 * _e273);
    }
    let _e277 = mapRegion_1[3u];
    flags = i32(_e277);
    let _e279 = flags;
    mode = (_e279 & 3i);
    let _e281 = flags;
    let _e283 = ((_e281 & 4i) == 0i);
    phi_330_ = _e283;
    if _e283 {
        let _e284 = backFace_u0028_();
        phi_330_ = _e284;
    }
    let _e286 = phi_330_;
    if _e286 {
        discard;
    }
    let _e287 = mode;
    let _e288 = (_e287 == 1i);
    phi_344_ = _e288;
    if _e288 {
        let _e290 = base_5[3u];
        let _e292 = mapRegion_1[2u];
        phi_344_ = (_e290 < _e292);
    }
    let _e295 = phi_344_;
    if _e295 {
        discard;
    }
    let _e296 = mode;
    if (_e296 != 2i) {
        base_5[3u] = 1f;
    }
    let _e299 = base_5;
    return _e299;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_100: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_18: vec3<f32>;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;

    let _e280 = world_1;
    let _e281 = dpdx(_e280);
    dx = _e281;
    let _e282 = world_1;
    let _e283 = dpdy(_e282);
    dy = _e283;
    param_100 = 2i;
    let _e284 = mapUV_u0028_i1_u003b((&param_100));
    normalUV = _e284;
    let _e285 = normalUV;
    let _e286 = dpdx(_e285);
    uvX = _e286;
    let _e287 = normalUV;
    let _e288 = dpdy(_e287);
    uvY = _e288;
    let _e290 = uvX[0u];
    let _e292 = uvY[1u];
    let _e295 = uvX[1u];
    let _e297 = uvY[0u];
    det_1 = ((_e290 * _e292) - (_e295 * _e297));
    let _e300 = det_1;
    let _e301 = det_1;
    let _e303 = uvX;
    let _e304 = uvX;
    let _e307 = uvY;
    let _e308 = uvY;
    if ((_e300 * _e301) <= ((0.0000000001f * dot(_e303, _e304)) * dot(_e307, _e308))) {
        let _e312 = (*n_12);
        return _e312;
    }
    let _e313 = dx;
    let _e315 = uvY[1u];
    let _e317 = dy;
    let _e319 = uvX[1u];
    let _e322 = det_1;
    du = (((_e313 * _e315) - (_e317 * _e319)) * sign(_e322));
    let _e325 = dy;
    let _e327 = uvX[0u];
    let _e329 = dx;
    let _e331 = uvY[0u];
    let _e334 = det_1;
    dv = (((_e325 * _e327) - (_e329 * _e331)) * sign(_e334));
    let _e337 = du;
    let _e338 = (*n_12);
    let _e339 = (*n_12);
    let _e340 = du;
    tangent = (_e337 - (_e338 * dot(_e339, _e340)));
    let _e344 = tangent;
    let _e345 = tangent;
    let _e347 = du;
    let _e348 = du;
    if (dot(_e344, _e345) <= (0.0000000001f * dot(_e347, _e348))) {
        let _e352 = (*n_12);
        return _e352;
    }
    let _e353 = tangent;
    tangent = normalize(_e353);
    let _e355 = (*n_12);
    let _e356 = tangent;
    bitangent = cross(_e355, _e356);
    let _e358 = bitangent;
    let _e359 = dv;
    handedness = dot(_e358, _e359);
    let _e361 = handedness;
    let _e362 = handedness;
    let _e364 = dv;
    let _e365 = dv;
    if ((_e361 * _e362) <= (0.0000000001f * dot(_e364, _e365))) {
        let _e369 = (*n_12);
        return _e369;
    }
    let _e370 = (*sampleRGB);
    local_18 = ((_e370 * 2f) - vec3(1f));
    let _e375 = emissionNormal_1[3u];
    let _e376 = local_18;
    let _e378 = (_e376.xy * _e375);
    local_18[0u] = _e378.x;
    local_18[1u] = _e378.y;
    let _e383 = tangent;
    let _e385 = local_18[0u];
    let _e387 = bitangent;
    let _e388 = handedness;
    let _e392 = local_18[1u];
    let _e395 = (*n_12);
    let _e397 = local_18[2u];
    param_101 = (((_e383 * _e385) + ((_e387 * sign(_e388)) * _e392)) + (_e395 * _e397));
    let _e400 = (*n_12);
    param_102 = _e400;
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    return _e401;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_13: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var param_105: i32;
    var encoded: vec3<f32>;
    var param_106: i32;
    var xy: vec2<f32>;
    var param_107: vec3<f32>;
    var param_108: vec3<f32>;
    var param_109: i32;
    var param_110: i32;
    var param_111: i32;
    var param_112: i32;
    var param_113: i32;
    var param_114: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_115: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var param_118: f32;
    var param_119: f32;
    var param_120: f32;
    var param_121: vec3<f32>;
    var param_122: vec3<f32>;
    var transmittedFraction: f32;
    var local_19: f32;
    var shadedBase: vec3<f32>;
    var v_8: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var l_5: vec3<f32>;
    var param_125: vec3<f32>;
    var param_126: vec3<f32>;
    var shadow_1: f32;
    var param_127: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var direct_1: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: f32;
    var param_134: f32;
    var param_135: vec3<f32>;
    var param_136: vec3<f32>;
    var param_137: vec3<f32>;
    var first_1: i32;
    var count_3: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_1: vec2<i32>;
    var range: f32;
    var slice: i32;
    var local_20: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_138: i32;
    var entry_1: vec2<f32>;
    var local_21: vec2<f32>;
    var k_4: i32;
    var item: i32;
    var i_6: i32;
    var param_139: i32;
    var offset_1: i32;
    var source: vec4<f32>;
    var param_140: i32;
    var intensity_1: vec4<f32>;
    var param_141: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_142: i32;
    var settings_1: vec4<f32>;
    var param_143: i32;
    var angle: f32;
    var param_144: i32;
    var param_145: bool;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: f32;
    var param_149: f32;
    var param_150: vec3<f32>;
    var param_151: f32;
    var param_152: f32;
    var param_153: vec3<f32>;
    var param_154: vec3<f32>;
    var param_155: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_156: vec3<f32>;
    var param_157: f32;
    var param_158: f32;
    var param_159: f32;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var param_162: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: f32;
    var param_165: f32;
    var param_166: vec3<f32>;
    var view_1: i32;
    var param_167: i32;
    var param_168: vec3<f32>;
    var param_169: vec3<f32>;
    var param_170: f32;
    var param_171: vec3<f32>;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var radiance: vec3<f32>;
    var param_175: vec3<f32>;
    var fresnelLoss: f32;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var param_179: vec3<f32>;
    var phi_4422_: bool;

    let _e397 = emissionNormal_1;
    emission = _e397.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e399 = surfaceNormal_1;
    param_103 = _e399;
    param_104 = vec3<f32>(0f, 1f, 0f);
    let _e400 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    n_13 = _e400;
    let _e401 = world_1;
    let _e402 = dpdx(_e401);
    dpdx_3 = _e402;
    let _e403 = world_1;
    let _e404 = dpdy(_e403);
    dpdy_3 = _e404;
    param_105 = 2i;
    let _e405 = hasMap_u0028_i1_u003b((&param_105));
    if _e405 {
        param_106 = 2i;
        let _e406 = mapUV_u0028_i1_u003b((&param_106));
        let _e407 = textureSample(normalMapTexture, normalMapSampler, _e406);
        encoded = _e407.xyz;
        let _e410 = mapRegion_1[3u];
        if ((i32(_e410) & 16i) != 0i) {
            let _e414 = encoded;
            xy = ((_e414.xy * 2f) - vec2(1f));
            let _e419 = xy;
            let _e420 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e419, _e420))))));
        }
        let _e428 = n_13;
        param_107 = _e428;
        let _e429 = encoded;
        param_108 = _e429;
        let _e430 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_107), (&param_108));
        n_13 = _e430;
    }
    param_109 = 4i;
    let _e431 = hasMap_u0028_i1_u003b((&param_109));
    if _e431 {
        param_110 = 4i;
        let _e432 = mapUV_u0028_i1_u003b((&param_110));
        let _e433 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e432);
        let _e434 = _e433.yz;
        orm[1u] = _e434.x;
        orm[2u] = _e434.y;
    }
    param_111 = 8i;
    let _e439 = hasMap_u0028_i1_u003b((&param_111));
    if _e439 {
        param_112 = 8i;
        let _e440 = mapUV_u0028_i1_u003b((&param_112));
        let _e441 = textureSample(occlusionMapTexture, occlusionMapSampler, _e440);
        orm[0u] = _e441.x;
    }
    param_113 = 16i;
    let _e444 = hasMap_u0028_i1_u003b((&param_113));
    if _e444 {
        param_114 = 16i;
        let _e445 = mapUV_u0028_i1_u003b((&param_114));
        let _e446 = textureSample(emissiveMapTexture, emissiveMapSampler, _e445);
        let _e448 = emission;
        emission = (_e448 * _e446.xyz);
    }
    let _e450 = mappedBase_u0028_();
    base_6 = _e450;
    let _e451 = backFace_u0028_();
    if _e451 {
        let _e452 = n_13;
        n_13 = -(_e452);
    }
    let _e455 = metalRoughOcclusion_1[0u];
    let _e457 = orm[2u];
    metallic_4 = clamp((_e455 * _e457), 0f, 1f);
    let _e461 = metalRoughOcclusion_1[1u];
    let _e463 = orm[1u];
    roughness_7 = clamp((_e461 * _e463), 0.045f, 1f);
    let _e467 = orm[0u];
    let _e469 = metalRoughOcclusion_1[2u];
    ao_3 = mix(1f, _e467, _e469);
    let _e474 = unnamed.weatherData[1i][3u];
    let _e475 = (_e474 > 0f);
    phi_4422_ = _e475;
    if !(_e475) {
        let _e479 = unnamed.weatherData[0i];
        let _e482 = unnamed.weatherData[0i];
        let _e487 = unnamed.weatherData[1i][0u];
        let _e492 = unnamed.weatherData[1i][1u];
        phi_4422_ = (((dot(_e479, _e482) + _e487) + _e492) > 0f);
    }
    let _e496 = phi_4422_;
    weather = _e496;
    if NO_WEATHER {
        weather = false;
    }
    let _e497 = weather;
    if _e497 {
        let _e498 = base_6;
        b_3 = _e498.xyz;
        let _e500 = surfaceNormal_1;
        param_115 = _e500;
        param_116 = vec3<f32>(0f, 1f, 0f);
        let _e501 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_115), (&param_116));
        let _e502 = b_3;
        param_117 = _e502;
        let _e503 = metallic_4;
        param_118 = _e503;
        let _e504 = roughness_7;
        param_119 = _e504;
        let _e505 = ao_3;
        param_120 = _e505;
        let _e506 = n_13;
        param_121 = _e506;
        param_122 = _e501;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
        let _e507 = param_117;
        b_3 = _e507;
        let _e508 = param_118;
        metallic_4 = _e508;
        let _e509 = param_119;
        roughness_7 = _e509;
        let _e510 = param_120;
        ao_3 = _e510;
        let _e511 = param_121;
        n_13 = _e511;
        let _e512 = b_3;
        base_6[0u] = _e512.x;
        base_6[1u] = _e512.y;
        base_6[2u] = _e512.z;
    }
    let _e522 = unnamed.localLights[2i][3u];
    if (_e522 > 0.5f) {
        let _e525 = metalRoughOcclusion_1[3u];
        let _e527 = metallic_4;
        local_19 = (clamp(_e525, 0f, 1f) * (1f - _e527));
    } else {
        local_19 = 0f;
    }
    let _e530 = local_19;
    transmittedFraction = _e530;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e531 = base_6;
    let _e533 = transmittedFraction;
    shadedBase = (_e531.xyz * (1f - _e533));
    let _e536 = camera_1;
    let _e538 = world_1;
    param_123 = (_e536.xyz - _e538);
    let _e540 = n_13;
    param_124 = _e540;
    let _e541 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_123), (&param_124));
    v_8 = _e541;
    let _e542 = sun_1;
    param_125 = _e542.xyz;
    param_126 = vec3<f32>(0f, 0f, 0f);
    let _e544 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    l_5 = _e544;
    let _e545 = surfaceNormal_1;
    param_127 = _e545;
    let _e546 = n_13;
    param_128 = _e546;
    let _e547 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    param_129 = _e547;
    let _e548 = dpdx_3;
    param_130 = _e548;
    let _e549 = dpdy_3;
    param_131 = _e549;
    let _e550 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131));
    shadow_1 = _e550;
    let _e551 = shadedBase;
    param_132 = _e551;
    let _e552 = metallic_4;
    param_133 = _e552;
    let _e553 = roughness_7;
    param_134 = _e553;
    let _e554 = n_13;
    param_135 = _e554;
    let _e555 = v_8;
    param_136 = _e555;
    let _e556 = l_5;
    param_137 = _e556;
    let _e557 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_132), (&param_133), (&param_134), (&param_135), (&param_136), (&param_137));
    let _e558 = shadow_1;
    direct_1 = (_e557 * _e558);
    first_1 = 0i;
    count_3 = 0i;
    let _e563 = unnamed.localLights[0i][0u];
    clustered = (_e563 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e565 = clustered;
    if _e565 {
        let _e568 = unnamed.localLights[1i];
        grid_3 = _e568;
        let _e571 = unnamed.localLights[2i];
        slices = _e571;
        let _e572 = screenPosition_1;
        let _e575 = screenPosition_1[2u];
        ndc_6 = (_e572.xy / vec2(_e575));
        let _e578 = ndc_6;
        let _e582 = grid_3;
        let _e586 = grid_3;
        tile_1 = vec2<i32>(clamp(floor((((_e578 * 0.5f) + vec2(0.5f)) * _e582.xy)), vec2<f32>(0f, 0f), (_e586.xy - vec2(1f))));
        let _e592 = world_1;
        let _e593 = camera_1;
        range = length((_e592 - _e593.xyz));
        let _e597 = range;
        let _e599 = slices[0u];
        if (_e597 <= _e599) {
            local_20 = 0i;
        } else {
            let _e601 = range;
            let _e603 = slices[0u];
            let _e607 = slices[1u];
            local_20 = i32(floor((log((_e601 / _e603)) * _e607)));
        }
        let _e611 = local_20;
        slice = _e611;
        let _e612 = slice;
        let _e614 = grid_3[2u];
        if (_e612 < i32(_e614)) {
            let _e617 = slice;
            let _e619 = grid_3[1u];
            let _e623 = tile_1[1u];
            let _e626 = grid_3[0u];
            let _e630 = tile_1[0u];
            cluster = ((((_e617 * i32(_e619)) + _e623) * i32(_e626)) + _e630);
            let _e633 = grid_3[3u];
            let _e635 = cluster;
            param_138 = (i32(_e633) + (_e635 / 2i));
            let _e638 = lightTexel_u0028_i1_u003b((&param_138));
            ranges = _e638;
            let _e639 = cluster;
            if ((_e639 & 1i) == 0i) {
                let _e642 = ranges;
                local_21 = _e642.xy;
            } else {
                let _e644 = ranges;
                local_21 = _e644.zw;
            }
            let _e646 = local_21;
            entry_1 = _e646;
            let _e648 = entry_1[0u];
            first_1 = i32(_e648);
            let _e651 = entry_1[1u];
            count_3 = i32(_e651);
        }
    }
    k_4 = 0i;
    loop {
        let _e653 = k_4;
        let _e654 = count_3;
        if (_e653 < _e654) {
            let _e656 = first_1;
            let _e657 = k_4;
            item = (_e656 + _e657);
            let _e662 = unnamed.localLights[2i][2u];
            let _e664 = item;
            param_139 = (i32(_e662) + (_e664 / 4i));
            let _e667 = lightTexel_u0028_i1_u003b((&param_139));
            let _e668 = item;
            let _e669 = (_e668 & 3i);
            i_6 = i32(select(select(select(_e667[0i], _e667[1i], (1i == _e669)), _e667[2i], (2i == _e669)), _e667[3i], (3i == _e669)));
            let _e685 = i_6;
            offset_1 = (4i * _e685);
            let _e687 = offset_1;
            param_140 = _e687;
            let _e688 = lightTexel_u0028_i1_u003b((&param_140));
            source = _e688;
            let _e689 = offset_1;
            param_141 = (_e689 + 1i);
            let _e691 = lightTexel_u0028_i1_u003b((&param_141));
            intensity_1 = _e691;
            let _e692 = intensity_1;
            if !(any((_e692.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e697 = source;
            let _e699 = world_1;
            delta = (_e697.xyz - _e699);
            let _e701 = delta;
            let _e702 = delta;
            d2_ = dot(_e701, _e702);
            let _e705 = source[3u];
            let _e707 = source[3u];
            r2_ = (_e705 * _e707);
            let _e709 = d2_;
            let _e711 = d2_;
            let _e712 = r2_;
            if ((_e709 <= 0.00000000000000000001f) || (_e711 >= _e712)) {
                continue;
            }
            let _e715 = delta;
            let _e716 = d2_;
            toward = (_e715 * inverseSqrt(_e716));
            let _e719 = n_13;
            let _e720 = toward;
            if (dot(_e719, _e720) <= 0f) {
                continue;
            }
            let _e723 = d2_;
            let _e724 = r2_;
            ratio = (_e723 / _e724);
            let _e726 = ratio;
            let _e727 = ratio;
            cutoff = max(0f, (1f - (_e726 * _e727)));
            let _e731 = cutoff;
            let _e732 = cutoff;
            let _e734 = d2_;
            attenuation = ((_e731 * _e732) / max(_e734, 0.0001f));
            let _e738 = intensity_1[3u];
            spot_1 = (_e738 > 0.5f);
            let _e740 = offset_1;
            param_142 = (_e740 + 2i);
            let _e742 = lightTexel_u0028_i1_u003b((&param_142));
            cone = _e742;
            let _e743 = offset_1;
            param_143 = (_e743 + 3i);
            let _e745 = lightTexel_u0028_i1_u003b((&param_143));
            settings_1 = _e745;
            let _e746 = spot_1;
            if _e746 {
                let _e747 = cone;
                let _e749 = toward;
                angle = dot(_e747.xyz, -(_e749));
                let _e752 = angle;
                let _e754 = cone[3u];
                if (_e752 <= _e754) {
                    continue;
                }
                let _e757 = settings_1[0u];
                let _e759 = cone[3u];
                if (_e757 > _e759) {
                    let _e762 = cone[3u];
                    let _e764 = settings_1[0u];
                    let _e765 = angle;
                    let _e767 = attenuation;
                    attenuation = (_e767 * smoothstep(_e762, _e764, _e765));
                }
            }
            let _e770 = settings_1[1u];
            if (_e770 > 0.5f) {
                let _e773 = settings_1[1u];
                let _e776 = d2_;
                param_144 = (i32(_e773) - 1i);
                let _e778 = spot_1;
                param_145 = _e778;
                let _e779 = source;
                param_146 = _e779.xyz;
                let _e781 = toward;
                param_147 = _e781;
                param_148 = sqrt(_e776);
                let _e783 = cone[3u];
                param_149 = _e783;
                let _e784 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                let _e785 = attenuation;
                attenuation = (_e785 * _e784);
            }
            let _e787 = shadedBase;
            param_150 = _e787;
            let _e788 = metallic_4;
            param_151 = _e788;
            let _e789 = roughness_7;
            param_152 = _e789;
            let _e790 = n_13;
            param_153 = _e790;
            let _e791 = v_8;
            param_154 = _e791;
            let _e792 = toward;
            param_155 = _e792;
            let _e793 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
            let _e794 = intensity_1;
            let _e797 = attenuation;
            let _e800 = direct_1;
            direct_1 = (_e800 + ((_e793 * _e794.xyz) * (_e797 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e802 = k_4;
            k_4 = (_e802 + 1i);
        }
    }
    let _e804 = shadedBase;
    param_156 = _e804;
    let _e805 = metallic_4;
    param_157 = _e805;
    let _e806 = roughness_7;
    param_158 = _e806;
    let _e807 = ao_3;
    param_159 = _e807;
    let _e808 = n_13;
    param_160 = _e808;
    let _e809 = v_8;
    param_161 = _e809;
    let _e810 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159), (&param_160), (&param_161), (&param_162));
    let _e811 = param_162;
    reflection_2 = _e811;
    ambient_1 = _e810;
    let _e812 = shadedBase;
    param_163 = _e812;
    let _e813 = metallic_4;
    param_164 = _e813;
    let _e814 = ao_3;
    param_165 = _e814;
    let _e815 = n_13;
    param_166 = _e815;
    let _e816 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166));
    flash_1 = _e816;
    let _e817 = debugView_u0028_();
    view_1 = _e817;
    let _e818 = view_1;
    if (_e818 != 0i) {
        let _e820 = direct_1;
        let _e821 = flash_1;
        let _e824 = sun_1[3u];
        let _e826 = ambient_1;
        let _e827 = reflection_2;
        let _e830 = sun_1[3u];
        let _e832 = reflection_2;
        let _e834 = sun_1[3u];
        let _e836 = view_1;
        param_167 = _e836;
        let _e837 = base_6;
        param_168 = _e837.xyz;
        let _e839 = n_13;
        param_169 = _e839;
        let _e840 = roughness_7;
        param_170 = _e840;
        param_171 = ((_e820 + _e821) * _e824);
        param_172 = ((_e826 - _e827) * _e830);
        param_173 = (_e832 * _e834);
        let _e841 = shadow_1;
        param_174 = _e841;
        let _e842 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174));
        return _e842;
    }
    let _e843 = flash_1;
    let _e844 = ambient_1;
    ambient_1 = (_e844 + _e843);
    let _e846 = direct_1;
    let _e847 = ambient_1;
    let _e849 = emission;
    param_175 = ((_e846 + _e847) + _e849);
    let _e851 = applyHaze_u0028_vf3_u003b((&param_175));
    let _e853 = sun_1[3u];
    radiance = (_e851 * _e853);
    let _e855 = transmittedFraction;
    if (_e855 > 0f) {
        let _e857 = n_13;
        let _e858 = v_8;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e857, _e858), 0f, 1f)), 5f)));
        let _e865 = n_13;
        param_176 = _e865;
        let _e866 = v_8;
        param_177 = _e866;
        let _e867 = roughness_7;
        param_178 = _e867;
        let _e868 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
        let _e869 = base_6;
        let _e872 = transmittedFraction;
        let _e873 = fresnelLoss;
        let _e877 = radiance;
        radiance = (_e877 + ((_e868 * _e869.xyz) * (_e872 * (1f - _e873))));
    }
    let _e880 = surfaceMode_1[1u];
    if (_e880 > 0.5f) {
        let _e882 = radiance;
        let _e885 = clamp(_e882, vec3(0f), vec3(65504f));
        let _e887 = base_6[3u];
        return vec4<f32>(_e885.x, _e885.y, _e885.z, _e887);
    }
    let _e892 = radiance;
    param_179 = _e892;
    let _e893 = linearToSrgb_u0028_vf3_u003b((&param_179));
    let _e895 = base_6[3u];
    return vec4<f32>(_e893.x, _e893.y, _e893.z, _e895);
}

fn main_1() {
    let _e263 = physicalColor_u0028_();
    pixel = _e263;
    let _e264 = debugView_u0028_();
    if (_e264 == 0i) {
        let _e266 = softEdge_u0028_();
        let _e268 = pixel[3u];
        pixel[3u] = (_e268 * _e266);
    }
    return;
}

@fragment
fn main(@location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(1) coord: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(11) @interpolate(flat) baseFactor: vec4<f32>, @location(0) albedo: vec4<f32>, @location(5) @interpolate(flat) camera: vec4<f32>, @location(10) screenPosition: vec4<f32>, @location(2) world: vec3<f32>, @location(6) @interpolate(flat) sun: vec4<f32>, @location(4) shadowCoord: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(12) @interpolate(flat) emissionNormal: vec4<f32>, @location(9) @interpolate(flat) surfaceMode: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(8) @interpolate(flat) fog: vec4<f32>, @location(13) @interpolate(flat) metalRoughOcclusion: vec4<f32>, @location(7) @interpolate(flat) pointSource: vec4<f32>) -> @location(0) vec4<f32> {
    mapRegion_1 = mapRegion;
    coord_1 = coord;
    gl_FrontFacing_1 = gl_FrontFacing;
    baseFactor_1 = baseFactor;
    albedo_1 = albedo;
    camera_1 = camera;
    screenPosition_1 = screenPosition;
    world_1 = world;
    sun_1 = sun;
    shadowCoord_1 = shadowCoord;
    surfaceNormal_1 = surfaceNormal;
    emissionNormal_1 = emissionNormal;
    surfaceMode_1 = surfaceMode;
    gl_FragCoord_1 = gl_FragCoord;
    fog_1 = fog;
    metalRoughOcclusion_1 = metalRoughOcclusion;
    pointSource_1 = pointSource;
    main_1();
    let _e35 = pixel;
    return _e35;
}
