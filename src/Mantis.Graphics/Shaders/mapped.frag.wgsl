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

    let _e261 = screenPosition_1[3u];
    reach = _e261;
    let _e262 = reach;
    if (_e262 <= 0f) {
        return 1f;
    }
    let _e264 = screenPosition_1;
    let _e267 = screenPosition_1[2u];
    ndc = (_e264.xy / vec2(_e267));
    let _e270 = ndc;
    uv = ((_e270 * 0.5f) + vec2(0.5f));
    let _e275 = uv[1u];
    uv[1u] = (1f - _e275);
    let _e278 = uv;
    let _e279 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e278, 0f);
    d = _e279.x;
    let _e281 = d;
    if (_e281 >= 1f) {
        return 1f;
    }
    let _e284 = unnamed.cameraInverse;
    let _e285 = ndc;
    let _e286 = d;
    hit = (_e284 * vec4<f32>(_e285.x, _e285.y, _e286, 1f));
    let _e292 = hit[3u];
    let _e293 = hit;
    let _e296 = (_e293.xyz / vec3(_e292));
    hit[0u] = _e296.x;
    hit[1u] = _e296.y;
    hit[2u] = _e296.z;
    let _e303 = hit;
    let _e305 = world_1;
    behind = (_e303.xyz - _e305);
    let _e307 = behind;
    let _e308 = world_1;
    let _e309 = camera_1;
    if (dot(_e307, (_e308 - _e309.xyz)) > 0f) {
        let _e314 = behind;
        local = length(_e314);
    } else {
        local = 0f;
    }
    let _e316 = local;
    gap = _e316;
    let _e317 = reach;
    let _e318 = gap;
    return smoothstep(0f, _e317, _e318);
}

fn debugView_u0028_() -> i32 {
    let _e253 = mapRegion_1[3u];
    return ((i32(_e253) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e253 = (*c);
    (*c) = clamp(_e253, vec3(0f), vec3(1f));
    let _e257 = (*c);
    let _e262 = (*c);
    let _e264 = (*c);
    return select(((pow(_e257, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e262 * 12.92f), (_e264 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e253 = (*c_1);
    let _e259 = (*c_1);
    let _e262 = (*c_1);
    return select(pow(((_e253 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e259 / vec3(12.92f)), (_e262 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_4091_: bool;

    let _e267 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e267));
    let _e270 = gl_FragCoord_1;
    let _e272 = size;
    uv_1 = (_e270.xy / _e272);
    let _e275 = surfaceMode_1[3u];
    if (_e275 > 0f) {
        let _e277 = (*v);
        let _e279 = (*n);
        let _e281 = surfaceMode_1[2u];
        ray = refract(-(_e277), _e279, (1f / max(_e281, 1f)));
        let _e286 = unnamed.cameraViewProjection;
        let _e287 = world_1;
        entry = (_e286 * vec4<f32>(_e287.x, _e287.y, _e287.z, 1f));
        let _e294 = unnamed.cameraViewProjection;
        let _e295 = world_1;
        let _e296 = ray;
        let _e298 = surfaceMode_1[3u];
        let _e300 = (_e295 + (_e296 * _e298));
        exitClip = (_e294 * vec4<f32>(_e300.x, _e300.y, _e300.z, 1f));
        let _e307 = entry[3u];
        let _e308 = (_e307 > 0f);
        phi_4091_ = _e308;
        if _e308 {
            let _e310 = exitClip[3u];
            phi_4091_ = (_e310 > 0f);
        }
        let _e313 = phi_4091_;
        if _e313 {
            let _e314 = exitClip;
            let _e317 = exitClip[3u];
            let _e320 = entry;
            let _e323 = entry[3u];
            screenShift = (((_e314.xy / vec2(_e317)) - (_e320.xy / vec2(_e323))) * 0.5f);
            let _e329 = screenShift[1u];
            screenShift[1u] = -(_e329);
            let _e332 = screenShift;
            let _e333 = uv_1;
            uv_1 = (_e333 + _e332);
        }
    }
    let _e335 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e335));
    let _e340 = uv_1;
    let _e341 = size;
    let _e344 = limit;
    let _e346 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e340, (vec2(0.5f) / _e341), _e344));
    c_2 = _e346.xyz;
    let _e348 = (*roughness);
    let _e349 = (*roughness);
    let _e353 = size[1u];
    blurTexels = (((_e348 * _e349) * 0.02f) * _e353);
    let _e355 = blurTexels;
    if (_e355 >= 1f) {
        let _e357 = blurTexels;
        let _e358 = size;
        step_ = (vec2(_e357) / _e358);
        let _e361 = uv_1;
        let _e363 = step_[0u];
        let _e365 = step_[1u];
        let _e368 = size;
        let _e371 = limit;
        let _e373 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e361 + vec2<f32>(_e363, _e365)), (vec2(0.5f) / _e368), _e371));
        let _e375 = c_2;
        c_2 = (_e375 + _e373.xyz);
        let _e377 = uv_1;
        let _e379 = step_[0u];
        let _e382 = step_[1u];
        let _e385 = size;
        let _e388 = limit;
        let _e390 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e377 + vec2<f32>(-(_e379), _e382)), (vec2(0.5f) / _e385), _e388));
        let _e392 = c_2;
        c_2 = (_e392 + _e390.xyz);
        let _e394 = uv_1;
        let _e396 = step_[0u];
        let _e398 = step_[1u];
        let _e402 = size;
        let _e405 = limit;
        let _e407 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e394 + vec2<f32>(_e396, -(_e398))), (vec2(0.5f) / _e402), _e405));
        let _e409 = c_2;
        c_2 = (_e409 + _e407.xyz);
        let _e411 = uv_1;
        let _e412 = step_;
        let _e414 = size;
        let _e417 = limit;
        let _e419 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e411 - _e412), (vec2(0.5f) / _e414), _e417));
        let _e421 = c_2;
        c_2 = (_e421 + _e419.xyz);
        let _e423 = c_2;
        c_2 = (_e423 * 0.2f);
    }
    let _e426 = surfaceMode_1[1u];
    if (_e426 > 0.5f) {
        let _e428 = c_2;
        local_1 = _e428;
    } else {
        let _e429 = c_2;
        param = _e429;
        let _e430 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e430;
    }
    let _e431 = local_1;
    return _e431;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e255 = sun_1;
    let _e257 = sun_1;
    if (dot(_e255.xyz, _e257.xyz) > 0.00000000000000000001f) {
        let _e261 = (*light);
        local_2 = (0.74f * (1f - pow(_e261, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e265 = local_2;
    away = _e265;
    let _e266 = fog_1;
    let _e268 = away;
    return mix(_e266.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e268));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_1: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e261 = fog_1[3u];
    if (_e261 <= 0f) {
        let _e263 = (*c_3);
        return _e263;
    }
    let _e264 = world_1;
    let _e265 = camera_1;
    path = (_e264 - _e265.xyz);
    let _e268 = path;
    dist = length(_e268);
    let _e270 = path;
    let _e271 = dist;
    let _e275 = sun_1;
    light_1 = max(0f, dot((_e270 / vec3(max(_e271, 0.001f))), _e275.xyz));
    let _e280 = fog_1[3u];
    let _e282 = dist;
    let _e287 = world_1[1u];
    air = (1f - exp(((-(_e280) * max(0f, (_e282 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e287 * 0.05f)), 0f, 1f))))));
    let _e296 = light_1;
    param_1 = _e296;
    let _e297 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e297;
    let _e298 = light_1;
    let _e301 = light_1;
    let _e306 = airColor;
    airColor = (_e306 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e298, 38f)) + (0.29f * pow(_e301, 7f)))));
    let _e308 = (*c_3);
    let _e309 = airColor;
    param_2 = _e309;
    let _e310 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e311 = air;
    return mix(_e308, _e310, vec3(_e311));
}

fn debugDraw_u0028_() -> i32 {
    let _e253 = mapRegion_1[3u];
    return (i32(_e253) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e266 = (*view);
    if (_e266 == 1i) {
        let _e268 = (*base);
        param_3 = _e268;
        let _e269 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e269;
    } else {
        let _e270 = (*view);
        if (_e270 == 2i) {
            let _e272 = (*n_1);
            c_4 = clamp(((_e272 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e279 = (*view);
            if (_e279 == 3i) {
                let _e281 = (*roughness_1);
                c_4 = vec3(_e281);
            } else {
                let _e283 = (*view);
                if (_e283 == 4i) {
                    let _e285 = world_1;
                    let _e286 = camera_1;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e285, _e286.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e295 = (*view);
                    if (_e295 == 5i) {
                        let _e297 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e297 + 1i)) * 10368889u) & 16777215u);
                        let _e302 = id;
                        let _e306 = id;
                        let _e311 = id;
                        c_4 = (vec3<f32>(f32((_e302 >> u32(16i))), f32(((_e306 >> u32(8i)) & 255u)), f32((_e311 & 255u))) / vec3(255f));
                    } else {
                        let _e317 = (*view);
                        if (_e317 == 6i) {
                            let _e319 = (*direct);
                            param_4 = _e319;
                            let _e320 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e320;
                        } else {
                            let _e321 = (*view);
                            if (_e321 == 7i) {
                                let _e323 = (*indirect);
                                param_5 = _e323;
                                let _e324 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e324;
                            } else {
                                let _e325 = (*view);
                                if (_e325 == 8i) {
                                    let _e327 = (*reflection);
                                    param_6 = _e327;
                                    let _e328 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e328;
                                } else {
                                    let _e329 = (*view);
                                    if (_e329 == 9i) {
                                        let _e331 = (*shadow);
                                        c_4 = vec3(_e331);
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
    let _e333 = c_4;
    return vec4<f32>(_e333.x, _e333.y, _e333.z, 1f);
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

    let _e266 = unnamed.weatherData[1i][3u];
    count = i32(_e266);
    let _e270 = unnamed.weatherData[2i];
    let _e275 = unnamed.weatherData[3i][3u];
    slant = (_e270.xy / vec2(max(_e275, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e279 = i;
        if (_e279 < 8i) {
            let _e281 = i;
            let _e282 = count;
            if (_e281 >= _e282) {
                break;
            }
            let _e284 = i;
            let _e289 = unnamed.weatherData[(4i + (2i * _e284))];
            lo = _e289.xyz;
            let _e291 = i;
            let _e296 = unnamed.weatherData[(5i + (2i * _e291))];
            hi = _e296.xyz;
            let _e299 = lo[1u];
            let _e301 = (*p)[1u];
            h = (_e299 - _e301);
            let _e303 = h;
            if (_e303 < 0f) {
                continue;
            }
            let _e305 = (*p);
            let _e307 = slant;
            let _e308 = h;
            q = (_e305.xz - (_e307 * _e308));
            let _e312 = q[0u];
            let _e314 = lo[0u];
            let _e317 = hi[0u];
            let _e319 = q[0u];
            let _e323 = q[1u];
            let _e325 = lo[2u];
            let _e328 = hi[2u];
            let _e330 = q[1u];
            inside = min(min((_e312 - _e314), (_e317 - _e319)), min((_e323 - _e325), (_e328 - _e330)));
            let _e334 = h;
            edge = (0.08f + (0.03f * _e334));
            let _e337 = cover;
            let _e338 = edge;
            let _e340 = edge;
            let _e341 = inside;
            cover = max(_e337, smoothstep(-(_e338), _e340, _e341));
            continue;
        } else {
            break;
        }
        continuing {
            let _e344 = i;
            i = (_e344 + 1i);
        }
    }
    let _e346 = cover;
    return _e346;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e262 = unnamed.weatherData[1i][2u];
    flash = _e262;
    let _e263 = flash;
    if (_e263 <= 0f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e265 = world_1;
    param_7 = _e265;
    let _e266 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e266));
    let _e269 = flash;
    let _e270 = open;
    let _e274 = unnamed.weatherData[3i];
    let _e277 = (*base_1);
    let _e279 = (*metallic);
    let _e282 = (*ao);
    let _e285 = (*n_2)[1u];
    return (((((_e274.xyz * (_e269 * _e270)) * _e277) * (1f - _e279)) * _e282) * (0.35f + (0.65f * max(_e285, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e254 = (*uv_2);
    let _e255 = (*pitch);
    let _e260 = (*pitch);
    return ((vec2(1f) + (_e254 * (_e255 - 2f))) / vec2(_e260));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_1962_: bool;

    let _e254 = (*ray_1);
    a = abs(_e254);
    let _e257 = a[0u];
    let _e259 = a[1u];
    let _e260 = (_e257 >= _e259);
    phi_1962_ = _e260;
    if _e260 {
        let _e262 = a[0u];
        let _e264 = a[2u];
        phi_1962_ = (_e262 >= _e264);
    }
    let _e267 = phi_1962_;
    if _e267 {
        let _e269 = (*ray_1)[0u];
        return select(1i, 0i, (_e269 >= 0f));
    }
    let _e273 = a[1u];
    let _e275 = a[2u];
    if (_e273 >= _e275) {
        let _e278 = (*ray_1)[1u];
        return select(3i, 2i, (_e278 >= 0f));
    }
    let _e282 = (*ray_1)[2u];
    return select(5i, 4i, (_e282 >= 0f));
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

    let _e262 = (*d_1);
    param_8 = _e262;
    let _e263 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e263;
    let _e264 = face;
    if (_e264 < 2i) {
        let _e266 = face;
        if (_e266 == 0i) {
            let _e269 = (*d_1)[2u];
            local_3 = -(_e269);
        } else {
            let _e272 = (*d_1)[2u];
            local_3 = _e272;
        }
        let _e273 = local_3;
        let _e275 = (*d_1)[1u];
        let _e279 = (*d_1)[0u];
        st = (vec2<f32>(_e273, -(_e275)) / vec2(abs(_e279)));
    } else {
        let _e283 = face;
        if (_e283 < 4i) {
            let _e286 = (*d_1)[0u];
            let _e287 = face;
            if (_e287 == 2i) {
                let _e290 = (*d_1)[2u];
                local_4 = _e290;
            } else {
                let _e292 = (*d_1)[2u];
                local_4 = -(_e292);
            }
            let _e294 = local_4;
            let _e297 = (*d_1)[1u];
            st = (vec2<f32>(_e286, _e294) / vec2(abs(_e297)));
        } else {
            let _e301 = face;
            if (_e301 == 4i) {
                let _e304 = (*d_1)[0u];
                local_5 = _e304;
            } else {
                let _e306 = (*d_1)[0u];
                local_5 = -(_e306);
            }
            let _e308 = local_5;
            let _e310 = (*d_1)[1u];
            let _e314 = (*d_1)[2u];
            st = (vec2<f32>(_e308, -(_e310)) / vec2(abs(_e314)));
        }
    }
    let _e318 = face;
    let _e321 = st;
    param_9 = ((_e321 * 0.5f) + vec2(0.5f));
    let _e325 = (*pitch_1);
    param_10 = _e325;
    let _e326 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e318), 0f) + _e326);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e261 = unnamed.localLights[0i][2u];
    c_5 = _e261;
    let _e265 = unnamed.localLights[0i][3u];
    s = _e265;
    let _e266 = c_5;
    let _e268 = (*direction)[0u];
    let _e270 = s;
    let _e272 = (*direction)[2u];
    let _e276 = (*direction)[1u];
    let _e277 = s;
    let _e279 = (*direction)[0u];
    let _e281 = c_5;
    let _e283 = (*direction)[2u];
    param_11 = vec3<f32>(((_e266 * _e268) - (_e270 * _e272)), _e276, ((_e277 * _e279) + (_e281 * _e283)));
    let _e287 = (*pitch_2);
    param_12 = _e287;
    let _e288 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e288;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e255 = (*face_1);
    let _e256 = (*layer);
    let _e261 = (*grid);
    let _e263 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e255 + vec2<f32>(0f, (6f + (8f * _e256)))) / _e261), 0f);
    return _e263.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e259 = (*roughness_2);
    row = (_e259 * 5f);
    let _e261 = (*face_2);
    let _e262 = row;
    let _e264 = (*layer_1);
    lo_1 = (_e261 + vec2<f32>(0f, (floor(_e262) + (8f * _e264))));
    let _e269 = (*face_2);
    let _e270 = row;
    let _e272 = (*layer_1);
    hi_1 = (_e269 + vec2<f32>(0f, (ceil(_e270) + (8f * _e272))));
    let _e277 = lo_1;
    let _e278 = (*grid_1);
    let _e280 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e277 / _e278), 0f);
    let _e282 = hi_1;
    let _e283 = (*grid_1);
    let _e285 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e282 / _e283), 0f);
    let _e287 = row;
    return mix(_e280.xyz, _e285.xyz, vec3(fract(_e287)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e262 = (*i_1);
    let _e267 = unnamed.reflectionData[(4i + (2i * _e262))];
    center = _e267.xyz;
    let _e269 = (*i_1);
    let _e274 = unnamed.reflectionData[(5i + (2i * _e269))];
    extents = _e274.xyz;
    let _e276 = center;
    let _e277 = extents;
    let _e279 = (*p_1);
    low = ((_e276 - _e277) - _e279);
    let _e281 = center;
    let _e282 = extents;
    let _e284 = (*p_1);
    high = ((_e281 + _e282) - _e284);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e286 = axis;
        if (_e286 < 3i) {
            let _e288 = axis;
            let _e290 = (*r)[_e288];
            if (abs(_e290) >= 0.000001f) {
                let _e293 = t;
                let _e294 = axis;
                let _e296 = low[_e294];
                let _e297 = axis;
                let _e299 = (*r)[_e297];
                let _e301 = axis;
                let _e303 = high[_e301];
                let _e304 = axis;
                let _e306 = (*r)[_e304];
                t = min(_e293, max((_e296 / _e299), (_e303 / _e306)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e310 = axis;
            axis = (_e310 + 1i);
        }
    }
    let _e312 = t;
    if (_e312 < 100000000000000000000000000000f) {
        let _e314 = (*p_1);
        let _e315 = (*r);
        let _e316 = t;
        let _e320 = center;
        local_6 = ((_e314 + (_e315 * max(_e316, 0f))) - _e320);
    } else {
        let _e322 = (*r);
        local_6 = _e322;
    }
    let _e323 = local_6;
    return _e323;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e259 = (*i_2);
    let _e264 = unnamed.reflectionData[(4i + (2i * _e259))];
    shape = _e264;
    let _e265 = (*i_2);
    let _e270 = unnamed.reflectionData[(5i + (2i * _e265))];
    size_1 = _e270;
    let _e271 = size_1;
    let _e273 = (*p_2);
    let _e274 = shape;
    inside_1 = (_e271.xyz - abs((_e273 - _e274.xyz)));
    let _e280 = inside_1[0u];
    let _e282 = inside_1[1u];
    let _e284 = inside_1[2u];
    margin = min(_e280, min(_e282, _e284));
    let _e287 = margin;
    if (_e287 <= 0f) {
        return 0f;
    }
    let _e290 = shape[3u];
    if (_e290 > 0f) {
        let _e292 = margin;
        let _e294 = shape[3u];
        local_7 = min((_e292 / _e294), 1f);
    } else {
        local_7 = 1f;
    }
    let _e297 = local_7;
    return _e297;
}

fn screenOcclusion_u0028_() -> f32 {
    let _e255 = unnamed.reflectionData[3i][0u];
    if (_e255 < 0.5f) {
        return 1f;
    }
    let _e257 = gl_FragCoord_1;
    let _e260 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e257.xy), 0i);
    return _e260.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e254 = (*ndc_1);
    uv_3 = ((_e254.xy * 0.5f) + vec2(0.5f));
    let _e260 = uv_3[1u];
    uv_3[1u] = (1f - _e260);
    let _e263 = uv_3;
    return _e263;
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
    var phi_3014_: bool;
    var phi_3022_: bool;
    var phi_3029_: bool;
    var phi_3133_: bool;
    var phi_3154_: bool;

    let _e307 = unnamed.reflectionData[0i];
    settings = _e307;
    let _e310 = unnamed.reflectionData[1i];
    history = _e310;
    let _e314 = unnamed.reflectionData[3i][1u];
    let _e315 = (_e314 < 0.5f);
    phi_3014_ = _e315;
    if !(_e315) {
        let _e318 = history[2u];
        phi_3014_ = (_e318 < 0.5f);
    }
    let _e321 = phi_3014_;
    phi_3022_ = _e321;
    if !(_e321) {
        let _e323 = (*roughness_3);
        let _e325 = history[0u];
        phi_3022_ = (_e323 >= _e325);
    }
    let _e328 = phi_3022_;
    phi_3029_ = _e328;
    if !(_e328) {
        let _e331 = settings[0u];
        phi_3029_ = (_e331 <= 0f);
    }
    let _e334 = phi_3029_;
    if _e334 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e335 = (*v_1);
    let _e337 = (*n_3);
    r_1 = reflect(-(_e335), _e337);
    let _e340 = settings[1u];
    reach_1 = _e340;
    let _e342 = settings[3u];
    thickness = _e342;
    let _e344 = settings[2u];
    steps = i32(_e344);
    let _e346 = camera_1;
    let _e348 = world_1;
    eyeDistance = distance(_e346.xyz, _e348);
    let _e350 = world_1;
    let _e351 = (*n_3);
    let _e352 = eyeDistance;
    start = (_e350 + (_e351 * max(0.01f, (0.002f * _e352))));
    last = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e357 = k;
        if (_e357 <= 64i) {
            let _e359 = k;
            let _e360 = steps;
            if (_e359 > _e360) {
                break;
            }
            let _e362 = k;
            let _e364 = steps;
            f = (f32(_e362) / f32(_e364));
            let _e367 = reach_1;
            let _e368 = f;
            let _e370 = f;
            t_1 = ((_e367 * _e368) * _e370);
            let _e372 = start;
            let _e373 = r_1;
            let _e374 = t_1;
            q_1 = (_e372 + (_e373 * _e374));
            let _e379 = unnamed.reflectionMatrices[0i];
            let _e380 = q_1;
            clip = (_e379 * vec4<f32>(_e380.x, _e380.y, _e380.z, 1f));
            let _e387 = clip[3u];
            if (_e387 <= 0f) {
                break;
            }
            let _e389 = clip;
            let _e392 = clip[3u];
            ndc_2 = (_e389.xyz / vec3(_e392));
            let _e395 = ndc_2;
            let _e399 = any((abs(_e395.xy) > vec2<f32>(1f, 1f)));
            phi_3133_ = _e399;
            if !(_e399) {
                let _e402 = ndc_2[2u];
                phi_3133_ = (_e402 > 1f);
            }
            let _e405 = phi_3133_;
            if _e405 {
                break;
            }
            let _e406 = ndc_2;
            param_13 = _e406;
            let _e407 = historyUV_u0028_vf3_u003b((&param_13));
            let _e408 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e407, 0f);
            d_2 = _e408.x;
            let _e410 = d_2;
            let _e411 = (_e410 < 1f);
            phi_3154_ = _e411;
            if _e411 {
                let _e412 = d_2;
                let _e414 = ndc_2[2u];
                phi_3154_ = (_e412 < _e414);
            }
            let _e417 = phi_3154_;
            if _e417 {
                let _e420 = unnamed.reflectionMatrices[1i];
                let _e421 = ndc_2;
                let _e422 = _e421.xy;
                let _e423 = d_2;
                h_1 = (_e420 * vec4<f32>(_e422.x, _e422.y, _e423, 1f));
                let _e428 = camera_1;
                let _e430 = q_1;
                let _e432 = camera_1;
                let _e434 = h_1;
                let _e437 = h_1[3u];
                gap_1 = (distance(_e428.xyz, _e430) - distance(_e432.xyz, (_e434.xyz / vec3(_e437))));
                let _e442 = gap_1;
                let _e443 = thickness;
                let _e444 = t_1;
                let _e445 = last;
                if (_e442 < (_e443 + (_e444 - _e445))) {
                    let _e449 = t_1;
                    found = _e449;
                    break;
                }
            }
            let _e450 = t_1;
            last = _e450;
            continue;
        } else {
            break;
        }
        continuing {
            let _e451 = k;
            k = (_e451 + 1i);
        }
    }
    let _e453 = found;
    if (_e453 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e455 = last;
    lo_2 = _e455;
    let _e456 = found;
    hi_2 = _e456;
    k_1 = 0i;
    loop {
        let _e457 = k_1;
        if (_e457 < 6i) {
            let _e459 = lo_2;
            let _e460 = hi_2;
            mid = (0.5f * (_e459 + _e460));
            let _e465 = unnamed.reflectionMatrices[0i];
            let _e466 = start;
            let _e467 = r_1;
            let _e468 = mid;
            let _e470 = (_e466 + (_e467 * _e468));
            clip_1 = (_e465 * vec4<f32>(_e470.x, _e470.y, _e470.z, 1f));
            let _e476 = clip_1;
            let _e479 = clip_1[3u];
            ndc_3 = (_e476.xyz / vec3(_e479));
            let _e482 = ndc_3;
            param_14 = _e482;
            let _e483 = historyUV_u0028_vf3_u003b((&param_14));
            let _e484 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e483, 0f);
            d_3 = _e484.x;
            let _e486 = d_3;
            let _e488 = ndc_3[2u];
            if (_e486 < _e488) {
                let _e490 = mid;
                hi_2 = _e490;
            } else {
                let _e491 = mid;
                lo_2 = _e491;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e492 = k_1;
            k_1 = (_e492 + 1i);
        }
    }
    let _e496 = unnamed.reflectionMatrices[0i];
    let _e497 = start;
    let _e498 = r_1;
    let _e499 = hi_2;
    let _e501 = (_e497 + (_e498 * _e499));
    clip_2 = (_e496 * vec4<f32>(_e501.x, _e501.y, _e501.z, 1f));
    let _e507 = clip_2;
    let _e510 = clip_2[3u];
    ndc_4 = (_e507.xyz / vec3(_e510));
    let _e513 = ndc_4;
    param_15 = _e513;
    let _e514 = historyUV_u0028_vf3_u003b((&param_15));
    uv_4 = _e514;
    let _e515 = uv_4;
    let _e516 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e515, 0f);
    d_4 = _e516.x;
    let _e518 = d_4;
    if (_e518 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e522 = unnamed.reflectionMatrices[1i];
    let _e523 = ndc_4;
    let _e524 = _e523.xy;
    let _e525 = d_4;
    h_2 = (_e522 * vec4<f32>(_e524.x, _e524.y, _e525, 1f));
    let _e530 = h_2;
    let _e533 = h_2[3u];
    hit_1 = (_e530.xyz / vec3(_e533));
    let _e538 = unnamed.reflectionMatrices[2i];
    let _e539 = hit_1;
    before = (_e538 * vec4<f32>(_e539.x, _e539.y, _e539.z, 1f));
    let _e546 = before[3u];
    if (_e546 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e548 = before;
    let _e551 = before[3u];
    previous = (_e548.xyz / vec3(_e551));
    let _e554 = previous;
    if any((abs(_e554.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e559 = previous;
    param_16 = _e559;
    let _e560 = historyUV_u0028_vf3_u003b((&param_16));
    back = _e560;
    let _e561 = back;
    let _e562 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e561, 0f);
    pd = _e562.x;
    let _e564 = pd;
    if (_e564 >= 1f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e568 = unnamed.reflectionMatrices[3i];
    let _e569 = previous;
    let _e570 = _e569.xy;
    let _e571 = pd;
    ph = (_e568 * vec4<f32>(_e570.x, _e570.y, _e571, 1f));
    let _e576 = thickness;
    let _e578 = camera_1;
    let _e580 = hit_1;
    tolerance = max((0.5f * _e576), (0.02f * distance(_e578.xyz, _e580)));
    let _e584 = ph;
    let _e587 = ph[3u];
    let _e590 = hit_1;
    let _e592 = tolerance;
    if (distance((_e584.xyz / vec3(_e587)), _e590) > _e592) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e594 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e594));
    let _e597 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e597));
    let _e602 = back;
    let _e603 = size_2;
    let _e606 = limit_1;
    let _e608 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e602, (vec2(0.5f) / _e603), _e606), 0f);
    c_6 = _e608.xyz;
    let _e610 = (*roughness_3);
    let _e611 = (*roughness_3);
    let _e613 = hi_2;
    let _e615 = camera_1;
    let _e617 = hit_1;
    spread = min((((_e610 * _e611) * _e613) / max(distance(_e615.xyz, _e617), 0.1f)), 0.05f);
    let _e622 = spread;
    let _e624 = size_2[1u];
    if ((_e622 * _e624) >= 1f) {
        let _e627 = spread;
        let _e629 = size_2[1u];
        let _e632 = size_2[0u];
        let _e634 = spread;
        o = vec2<f32>(((_e627 * _e629) / _e632), _e634);
        let _e636 = back;
        let _e637 = o;
        let _e639 = size_2;
        let _e642 = limit_1;
        let _e644 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e636 + _e637), (vec2(0.5f) / _e639), _e642), 0f);
        let _e646 = c_6;
        c_6 = (_e646 + _e644.xyz);
        let _e648 = back;
        let _e649 = o;
        let _e651 = size_2;
        let _e654 = limit_1;
        let _e656 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e648 - _e649), (vec2(0.5f) / _e651), _e654), 0f);
        let _e658 = c_6;
        c_6 = (_e658 + _e656.xyz);
        let _e660 = back;
        let _e662 = o[0u];
        let _e664 = o[1u];
        let _e668 = size_2;
        let _e671 = limit_1;
        let _e673 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e660 + vec2<f32>(_e662, -(_e664))), (vec2(0.5f) / _e668), _e671), 0f);
        let _e675 = c_6;
        c_6 = (_e675 + _e673.xyz);
        let _e677 = back;
        let _e679 = o[0u];
        let _e682 = o[1u];
        let _e685 = size_2;
        let _e688 = limit_1;
        let _e690 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e677 + vec2<f32>(-(_e679), _e682)), (vec2(0.5f) / _e685), _e688), 0f);
        let _e692 = c_6;
        c_6 = (_e692 + _e690.xyz);
        let _e694 = c_6;
        c_6 = (_e694 * 0.2f);
    }
    let _e697 = surfaceMode_1[1u];
    if (_e697 < 0.5f) {
        let _e699 = c_6;
        param_17 = _e699;
        let _e700 = srgbToLinear_u0028_vf3_u003b((&param_17));
        c_6 = _e700;
    }
    let _e702 = sun_1[3u];
    let _e704 = c_6;
    c_6 = (_e704 / vec3(max(_e702, 0.000001f)));
    let _e707 = uv_4;
    let _e708 = uv_4;
    let _e712 = back;
    let _e713 = back;
    edge_1 = min(min(_e707, (vec2(1f) - _e708)), min(_e712, (vec2(1f) - _e713)));
    let _e719 = edge_1[0u];
    let _e721 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e719, _e721));
    let _e724 = hi_2;
    let _e725 = reach_1;
    let _e729 = confidence;
    confidence = (_e729 * (1f - smoothstep(0.75f, 1f, (_e724 / _e725))));
    let _e732 = history[0u];
    let _e735 = history[0u];
    let _e736 = (*roughness_3);
    let _e739 = confidence;
    confidence = (_e739 * (1f - smoothstep((0.7f * _e732), _e735, _e736)));
    let _e741 = r_1;
    let _e742 = (*v_1);
    let _e746 = confidence;
    confidence = (_e746 * (1f - smoothstep(0.55f, 0.9f, dot(_e741, _e742))));
    let _e748 = c_6;
    let _e749 = max(_e748, vec3<f32>(0f, 0f, 0f));
    let _e750 = confidence;
    let _e752 = settings[0u];
    return vec4<f32>(_e749.x, _e749.y, _e749.z, (_e750 * _e752));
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

    let _e318 = unnamed.localLights[0i][1u];
    intensity = _e318;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e319 = (*n_4);
    param_18 = _e319;
    let _e320 = (*v_2);
    param_19 = _e320;
    let _e321 = (*roughness_4);
    param_20 = _e321;
    let _e322 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_18), (&param_19), (&param_20));
    traced = _e322;
    let _e323 = screenOcclusion_u0028_();
    let _e324 = (*ao_1);
    (*ao_1) = (_e324 * _e323);
    let _e326 = intensity;
    if (_e326 < 0f) {
        let _e328 = (*base_2);
        let _e330 = (*metallic_1);
        ambient = ((_e328 * 0.12f) * (1f - _e330));
        let _e334 = traced[3u];
        if (_e334 > 0f) {
            let _e336 = (*n_4);
            let _e337 = (*v_2);
            nv = clamp(dot(_e336, _e337), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e340 = (*roughness_4);
            let _e341 = c0_;
            let _e343 = c1_;
            q_2 = ((_e341 * _e340) + _e343);
            let _e346 = q_2[0u];
            let _e348 = q_2[0u];
            let _e350 = nv;
            let _e355 = q_2[0u];
            let _e358 = q_2[1u];
            a004_ = ((min((_e346 * _e348), exp2((-9.28f * _e350))) * _e355) + _e358);
            let _e360 = a004_;
            let _e362 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e360) + _e362.zw);
            let _e365 = traced;
            let _e368 = traced[3u];
            let _e370 = (*base_2);
            let _e371 = (*metallic_1);
            let _e375 = ab[0u];
            let _e378 = ab[1u];
            let _e382 = (*ao_1);
            (*reflection_1) = (((_e365.xyz * _e368) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e370, vec3(_e371)) * _e375) + vec3(_e378))) * _e382);
        }
        let _e384 = ambient;
        let _e385 = (*ao_1);
        let _e387 = (*reflection_1);
        return ((_e384 * _e385) + _e387);
    }
    let _e392 = unnamed.reflectionData[2i][1u];
    layers = max(_e392, 1f);
    let _e394 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e394));
    let _e397 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e397).x) / 6f);
    let _e402 = (*v_2);
    let _e404 = (*n_4);
    r_2 = reflect(-(_e402), _e404);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e409 = unnamed.reflectionData[2i][0u];
    probes = i32(_e409);
    i_3 = 0i;
    loop {
        let _e411 = i_3;
        if (_e411 < 4i) {
            let _e413 = i_3;
            let _e414 = probes;
            let _e416 = rest;
            if ((_e413 >= _e414) || (_e416 <= 0f)) {
                break;
            }
            let _e419 = i_3;
            param_21 = _e419;
            let _e420 = world_1;
            param_22 = _e420;
            let _e421 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_21), (&param_22));
            let _e422 = rest;
            w = min(_e421, _e422);
            let _e424 = w;
            if (_e424 <= 0f) {
                continue;
            }
            let _e426 = w;
            let _e427 = i_3;
            let _e433 = unnamed.reflectionData[(5i + (2i * _e427))][3u];
            scale = (_e426 * _e433);
            let _e435 = scale;
            let _e436 = i_3;
            param_23 = _e436;
            let _e437 = world_1;
            param_24 = _e437;
            let _e438 = r_2;
            param_25 = _e438;
            let _e439 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_23), (&param_24), (&param_25));
            param_26 = _e439;
            let _e440 = pitch_3;
            param_27 = _e440;
            let _e441 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_26), (&param_27));
            let _e442 = i_3;
            param_28 = _e441;
            param_29 = f32((_e442 + 1i));
            let _e445 = (*roughness_4);
            param_30 = _e445;
            let _e446 = grid_2;
            param_31 = _e446;
            let _e447 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_28), (&param_29), (&param_30), (&param_31));
            let _e449 = prefiltered;
            prefiltered = (_e449 + (_e447 * _e435));
            let _e451 = scale;
            let _e452 = (*n_4);
            param_32 = _e452;
            let _e453 = pitch_3;
            param_33 = _e453;
            let _e454 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_32), (&param_33));
            let _e455 = i_3;
            param_34 = _e454;
            param_35 = f32((_e455 + 1i));
            let _e458 = grid_2;
            param_36 = _e458;
            let _e459 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_34), (&param_35), (&param_36));
            let _e461 = irradianceOverPi;
            irradianceOverPi = (_e461 + (_e459 * _e451));
            let _e463 = w;
            let _e464 = rest;
            rest = (_e464 - _e463);
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = i_3;
            i_3 = (_e466 + 1i);
        }
    }
    let _e468 = rest;
    if (_e468 > 0f) {
        let _e470 = rest;
        let _e471 = intensity;
        let _e473 = r_2;
        param_37 = _e473;
        let _e474 = pitch_3;
        param_38 = _e474;
        let _e475 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_37), (&param_38));
        param_39 = _e475;
        param_40 = 0f;
        let _e476 = (*roughness_4);
        param_41 = _e476;
        let _e477 = grid_2;
        param_42 = _e477;
        let _e478 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_39), (&param_40), (&param_41), (&param_42));
        let _e480 = prefiltered;
        prefiltered = (_e480 + (_e478 * (_e470 * _e471)));
        let _e482 = rest;
        let _e483 = intensity;
        let _e485 = (*n_4);
        param_43 = _e485;
        let _e486 = pitch_3;
        param_44 = _e486;
        let _e487 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_43), (&param_44));
        param_45 = _e487;
        param_46 = 0f;
        let _e488 = grid_2;
        param_47 = _e488;
        let _e489 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_45), (&param_46), (&param_47));
        let _e491 = irradianceOverPi;
        irradianceOverPi = (_e491 + (_e489 * (_e482 * _e483)));
    }
    let _e493 = prefiltered;
    let _e494 = traced;
    let _e497 = traced[3u];
    prefiltered = mix(_e493, _e494.xyz, vec3(_e497));
    let _e500 = (*n_4);
    let _e501 = (*v_2);
    let _e504 = (*roughness_4);
    param_48 = vec2<f32>(clamp(dot(_e500, _e501), 0f, 1f), _e504);
    let _e506 = pitch_3;
    param_49 = _e506;
    let _e507 = innerTile_u0028_vf2_u003b_f1_u003b((&param_48), (&param_49));
    lut = _e507;
    let _e508 = lut;
    let _e510 = grid_2;
    let _e512 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e508 + vec2<f32>(0f, 7f)) / _e510), 0f);
    ab_1 = _e512.xy;
    let _e514 = (*base_2);
    let _e515 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e514, vec3(_e515));
    let _e518 = f0_;
    let _e520 = ab_1[0u];
    let _e523 = ab_1[1u];
    f_1 = ((_e518 * _e520) + vec3(_e523));
    let _e526 = (*ao_1);
    let _e527 = prefiltered;
    let _e529 = f_1;
    (*reflection_1) = ((_e527 * _e526) * _e529);
    let _e531 = (*reflection_1);
    let _e532 = (*ao_1);
    let _e533 = irradianceOverPi;
    let _e535 = (*base_2);
    let _e537 = (*metallic_1);
    let _e540 = f_1;
    return (_e531 + ((((_e533 * _e532) * _e535) * (1f - _e537)) * (vec3(1f) - _e540)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e256 = (*v_3);
    let _e257 = (*v_3);
    length2_ = dot(_e256, _e257);
    let _e259 = length2_;
    if (_e259 > 0.00000000000000000001f) {
        let _e261 = (*v_3);
        let _e262 = length2_;
        local_8 = (_e261 * inverseSqrt(_e262));
    } else {
        let _e265 = (*fallback);
        local_8 = _e265;
    }
    let _e266 = local_8;
    return _e266;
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
    var phi_2119_: bool;
    var phi_2130_: bool;

    let _e283 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e283));
    let _e286 = size_3;
    tile = (_e286 / vec2<f32>(6f, 4f));
    let _e288 = (*distanceToLight);
    let _e291 = tile[0u];
    footprint = ((2f * _e288) / _e291);
    let _e293 = (*spot);
    if _e293 {
        let _e294 = (*outerCos);
        let _e295 = (*outerCos);
        let _e300 = (*outerCos);
        let _e304 = footprint;
        footprint = (_e304 * min(1f, (sqrt(max(0f, (1f - (_e294 * _e295)))) / max(0.001f, _e300))));
    }
    let _e306 = surfaceNormal_1;
    param_50 = _e306;
    param_51 = vec3<f32>(0f, 1f, 0f);
    let _e307 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_50), (&param_51));
    normal = _e307;
    let _e308 = normal;
    let _e309 = (*l);
    nl = dot(_e308, _e309);
    let _e311 = nl;
    if (_e311 < 0f) {
        let _e313 = normal;
        normal = -(_e313);
    }
    let _e315 = world_1;
    let _e316 = footprint;
    let _e317 = normal;
    let _e318 = nl;
    let _e319 = nl;
    let _e325 = (*l);
    receiver = (_e315 + (((_e317 * sqrt(max(0f, (1f - (_e318 * _e319))))) + (_e325 * 0.125f)) * _e316));
    let _e330 = (*spot);
    if _e330 {
        local_9 = 0i;
    } else {
        let _e331 = receiver;
        let _e332 = (*position);
        param_52 = (_e331 - _e332);
        let _e334 = pointFace_u0028_vf3_u003b((&param_52));
        local_9 = _e334;
    }
    let _e335 = local_9;
    face_3 = _e335;
    let _e336 = (*slot);
    let _e338 = face_3;
    let _e342 = unnamed.localMatrices[((6i * _e336) + _e338)];
    let _e343 = receiver;
    clip_3 = (_e342 * vec4<f32>(_e343.x, _e343.y, _e343.z, 1f));
    let _e350 = clip_3[3u];
    if (_e350 <= 0f) {
        return 1f;
    }
    let _e352 = clip_3;
    let _e355 = clip_3[3u];
    p_3 = (_e352.xyz / vec3(_e355));
    let _e359 = p_3[2u];
    let _e360 = (_e359 < 0f);
    phi_2119_ = _e360;
    if !(_e360) {
        let _e363 = p_3[2u];
        phi_2119_ = (_e363 > 1f);
    }
    let _e366 = phi_2119_;
    phi_2130_ = _e366;
    if !(_e366) {
        let _e368 = p_3;
        phi_2130_ = any((abs(_e368.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e374 = phi_2130_;
    if _e374 {
        return 1f;
    }
    let _e375 = p_3;
    uv_5 = ((_e375.xy * 0.5f) + vec2(0.5f));
    let _e381 = uv_5[1u];
    uv_5[1u] = (1f - _e381);
    let _e384 = uv_5;
    let _e385 = tile;
    texel = ((_e384 * _e385) - vec2(0.5f));
    let _e389 = texel;
    first = (floor(_e389) + vec2(0.5f));
    let _e393 = tile;
    let _e394 = face_3;
    let _e396 = (*slot);
    origin = (_e393 * vec2<f32>(f32(_e394), f32(_e396)));
    let _e400 = origin;
    let _e401 = first;
    let _e402 = tile;
    let _e407 = size_3;
    lo_3 = ((_e400 + clamp(_e401, vec2<f32>(0.5f, 0.5f), (_e402 - vec2(0.5f)))) / _e407);
    let _e409 = origin;
    let _e410 = first;
    let _e413 = tile;
    let _e418 = size_3;
    hi_3 = ((_e409 + clamp((_e410 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e413 - vec2(0.5f)))) / _e418);
    let _e420 = texel;
    f_2 = fract(_e420);
    let _e423 = p_3[2u];
    z = (_e423 - 0.0000005f);
    let _e425 = z;
    let _e426 = lo_3;
    let _e427 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e426, 0f);
    a_1 = step(_e425, _e427.x);
    let _e430 = z;
    let _e432 = hi_3[0u];
    let _e434 = lo_3[1u];
    let _e436 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e432, _e434), 0f);
    b = step(_e430, _e436.x);
    let _e439 = z;
    let _e441 = lo_3[0u];
    let _e443 = hi_3[1u];
    let _e445 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e441, _e443), 0f);
    c_7 = step(_e439, _e445.x);
    let _e448 = z;
    let _e449 = hi_3;
    let _e450 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e449, 0f);
    d_5 = step(_e448, _e450.x);
    let _e453 = a_1;
    let _e454 = b;
    let _e456 = f_2[0u];
    let _e458 = c_7;
    let _e459 = d_5;
    let _e461 = f_2[0u];
    let _e464 = f_2[1u];
    return mix(mix(_e453, _e454, _e456), mix(_e458, _e459, _e461), _e464);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e253 = (*index);
    let _e255 = (*index);
    let _e259 = textureLoad(localLightDataTexture, vec2<i32>((_e253 & 255i), (_e255 >> u32(8i))), 0i);
    return _e259;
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

    let _e275 = (*v_4);
    let _e276 = (*l_1);
    param_53 = (_e275 + _e276);
    let _e278 = (*n_5);
    param_54 = _e278;
    let _e279 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_53), (&param_54));
    h_3 = _e279;
    let _e280 = (*n_5);
    let _e281 = (*l_1);
    nl_1 = clamp(dot(_e280, _e281), 0f, 1f);
    let _e284 = (*n_5);
    let _e285 = (*v_4);
    nv_1 = clamp(dot(_e284, _e285), 0f, 1f);
    let _e288 = (*n_5);
    let _e289 = h_3;
    nh = clamp(dot(_e288, _e289), 0f, 1f);
    let _e292 = (*v_4);
    let _e293 = h_3;
    vh = clamp(dot(_e292, _e293), 0f, 1f);
    let _e296 = (*roughness_5);
    let _e297 = (*roughness_5);
    alpha = (_e296 * _e297);
    let _e299 = alpha;
    let _e300 = alpha;
    a2_ = (_e299 * _e300);
    let _e302 = nh;
    let _e303 = nh;
    let _e306 = a2_;
    let _e307 = nh;
    let _e309 = nh;
    f_3 = ((1f - (_e302 * _e303)) + ((_e306 * _e307) * _e309));
    let _e312 = a2_;
    let _e313 = f_3;
    let _e315 = f_3;
    distribution = (_e312 / ((3.1415927f * _e313) * _e315));
    let _e318 = nl_1;
    let _e319 = nv_1;
    let _e320 = nv_1;
    let _e322 = a2_;
    let _e325 = a2_;
    let _e329 = nv_1;
    let _e330 = nl_1;
    let _e331 = nl_1;
    let _e333 = a2_;
    let _e336 = a2_;
    smith = ((_e318 * sqrt((((_e319 * _e320) * (1f - _e322)) + _e325))) + (_e329 * sqrt((((_e330 * _e331) * (1f - _e333)) + _e336))));
    let _e341 = smith;
    if (_e341 > 0f) {
        let _e343 = distribution;
        let _e344 = smith;
        local_10 = (_e343 * (0.5f / _e344));
    } else {
        local_10 = 0f;
    }
    let _e347 = local_10;
    specular = _e347;
    let _e348 = vh;
    schlick = pow((1f - _e348), 5f);
    let _e351 = (*base_3);
    let _e354 = specular;
    let _e356 = schlick;
    dielectric = mix((_e351 / vec3(3.1415927f)), vec3(_e354), vec3((0.04f + (0.96f * _e356))));
    let _e361 = (*base_3);
    let _e362 = schlick;
    let _e365 = specular;
    metal = (mix(_e361, vec3<f32>(1f, 1f, 1f), vec3(_e362)) * _e365);
    let _e367 = nl_1;
    let _e369 = dielectric;
    let _e370 = metal;
    let _e371 = (*metallic_2);
    return (mix(_e369, _e370, vec3(_e371)) * (3.1415927f * _e367));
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
    var phi_981_: bool;
    var phi_1046_: bool;
    var phi_1053_: bool;

    let _e267 = unnamed.cascadeSettings[2u];
    reach_2 = _e267;
    let _e268 = reach_2;
    let _e269 = (_e268 <= 0f);
    phi_981_ = _e269;
    if !(_e269) {
        let _e271 = (*n_6);
        let _e272 = (*l_2);
        phi_981_ = (dot(_e271, _e272) <= 0f);
    }
    let _e276 = phi_981_;
    if _e276 {
        return 1f;
    }
    let _e277 = (*p_4);
    let _e278 = (*n_6);
    let _e279 = reach_2;
    start_1 = (_e277 + (_e278 * (0.02f * _e279)));
    k_2 = 1i;
    loop {
        let _e283 = k_2;
        if (_e283 <= 8i) {
            let _e285 = start_1;
            let _e286 = (*l_2);
            let _e287 = reach_2;
            let _e288 = k_2;
            q_3 = (_e285 + (_e286 * ((_e287 * f32(_e288)) / 8f)));
            let _e295 = unnamed.cameraViewProjection;
            let _e296 = q_3;
            clip_4 = (_e295 * vec4<f32>(_e296.x, _e296.y, _e296.z, 1f));
            let _e303 = clip_4[3u];
            if (_e303 <= 0f) {
                break;
            }
            let _e305 = clip_4;
            let _e308 = clip_4[3u];
            ndc_5 = (_e305.xyz / vec3(_e308));
            let _e311 = ndc_5;
            let _e315 = any((abs(_e311.xy) > vec2<f32>(1f, 1f)));
            phi_1046_ = _e315;
            if !(_e315) {
                let _e318 = ndc_5[2u];
                phi_1046_ = (_e318 < 0f);
            }
            let _e321 = phi_1046_;
            phi_1053_ = _e321;
            if !(_e321) {
                let _e324 = ndc_5[2u];
                phi_1053_ = (_e324 > 1f);
            }
            let _e327 = phi_1053_;
            if _e327 {
                break;
            }
            let _e328 = ndc_5;
            uv_6 = ((_e328.xy * 0.5f) + vec2(0.5f));
            let _e334 = uv_6[1u];
            uv_6[1u] = (1f - _e334);
            let _e337 = uv_6;
            let _e338 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e337, 0f);
            d_6 = _e338.x;
            let _e340 = d_6;
            let _e342 = ndc_5[2u];
            if (_e340 >= _e342) {
                continue;
            }
            let _e345 = unnamed.cameraInverse;
            let _e346 = ndc_5;
            let _e347 = _e346.xy;
            let _e348 = d_6;
            hit_2 = (_e345 * vec4<f32>(_e347.x, _e347.y, _e348, 1f));
            let _e354 = hit_2[3u];
            let _e355 = hit_2;
            let _e358 = (_e355.xyz / vec3(_e354));
            hit_2[0u] = _e358.x;
            hit_2[1u] = _e358.y;
            hit_2[2u] = _e358.z;
            let _e365 = camera_1;
            let _e367 = q_3;
            let _e369 = camera_1;
            let _e371 = hit_2;
            gap_2 = (distance(_e365.xyz, _e367) - distance(_e369.xyz, _e371.xyz));
            let _e375 = gap_2;
            let _e376 = reach_2;
            let _e379 = gap_2;
            let _e380 = reach_2;
            if ((_e375 > (0.01f * _e376)) && (_e379 < _e380)) {
                let _e383 = k_2;
                return (f32((_e383 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e387 = k_2;
            k_2 = (_e387 + 1i);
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

    let _e281 = (*i_4);
    let _e284 = unnamed.cascadeTexels[_e281];
    texel_1 = _e284;
    let _e287 = unnamed.cascadeView[3u];
    count_1 = _e287;
    let _e288 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e288).y);
    let _e294 = unnamed.cascadeSettings[1u];
    let _e295 = texel_1;
    let _e296 = size_4;
    let _e299 = size_4;
    radius = max((_e294 / (_e295 * _e296)), (1.5f / _e299));
    let _e302 = (*i_4);
    let _e305 = unnamed.cascadeMatrices[_e302];
    m = _e305;
    let _e306 = m;
    let _e307 = (*p_5);
    let _e308 = (*n_7);
    let _e309 = texel_1;
    let _e312 = (_e307 + (_e308 * (1.4f * _e309)));
    c_8 = (_e306 * vec4<f32>(_e312.x, _e312.y, _e312.z, 1f));
    let _e318 = m;
    let _e319 = (*dpdx_);
    ex = (_e318 * vec4<f32>(_e319.x, _e319.y, _e319.z, 0f)).xyz;
    let _e326 = m;
    let _e327 = (*dpdy_);
    ey = (_e326 * vec4<f32>(_e327.x, _e327.y, _e327.z, 0f)).xyz;
    let _e334 = ex;
    ux = (_e334.xy * 0.5f);
    let _e337 = ey;
    uy = (_e337.xy * 0.5f);
    let _e340 = c_8;
    uv_7 = ((_e340.xy * 0.5f) + vec2(0.5f));
    let _e346 = uv_7[1u];
    uv_7[1u] = (1f - _e346);
    let _e350 = ux[1u];
    ux[1u] = -(_e350);
    let _e354 = uy[1u];
    uy[1u] = -(_e354);
    let _e358 = ux[0u];
    let _e360 = uy[1u];
    let _e363 = ux[1u];
    let _e365 = uy[0u];
    det = ((_e358 * _e360) - (_e363 * _e365));
    let _e368 = det;
    if (abs(_e368) > 0.00000000000001f) {
        let _e372 = ex[2u];
        let _e374 = uy[1u];
        let _e377 = ey[2u];
        let _e379 = ux[1u];
        let _e383 = ey[2u];
        let _e385 = ux[0u];
        let _e388 = ex[2u];
        let _e390 = uy[0u];
        let _e394 = det;
        local_11 = (vec2<f32>(((_e372 * _e374) - (_e377 * _e379)), ((_e383 * _e385) - (_e388 * _e390))) / vec2(_e394));
    } else {
        local_11 = vec2<f32>(0f, 0f);
    }
    let _e397 = local_11;
    slope = _e397;
    let _e398 = radius;
    let _e400 = texel_1;
    let _e402 = size_4;
    let _e404 = (*i_4);
    let _e407 = unnamed.cascadeDepths[_e404];
    limit_2 = ((((4f * _e398) * _e400) * _e402) / _e407);
    let _e410 = c_8[2u];
    let _e411 = texel_1;
    let _e413 = (*i_4);
    let _e416 = unnamed.cascadeDepths[_e413];
    let _e419 = slope;
    let _e421 = size_4;
    let _e423 = limit_2;
    z_1 = ((_e410 - ((0.6f * _e411) / _e416)) - min((length(_e419) / _e421), _e423));
    let _e426 = size_4;
    lo_4 = vec2((0.5f / _e426));
    let _e429 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e429);
    v_5 = 0f;
    k_3 = 0i;
    loop {
        let _e431 = k_3;
        if (_e431 < 12i) {
            let _e433 = k_3;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e435 = indexable[_e433];
            let _e436 = radius;
            offset = (_e435 * _e436);
            let _e438 = uv_7;
            let _e439 = offset;
            let _e441 = lo_4;
            let _e442 = hi_4;
            q_4 = clamp((_e438 + _e439), _e441, _e442);
            let _e444 = z_1;
            let _e445 = slope;
            let _e446 = offset;
            let _e448 = limit_2;
            let _e450 = limit_2;
            plane = (_e444 + clamp(dot(_e445, _e446), -(_e448), _e450));
            let _e453 = plane;
            let _e454 = (*i_4);
            let _e457 = q_4[0u];
            let _e459 = count_1;
            let _e462 = q_4[1u];
            let _e464 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e454) + _e457) / _e459), _e462), 0f);
            let _e467 = v_5;
            v_5 = (_e467 + step(_e453, _e464.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e469 = k_3;
            k_3 = (_e469 + 1i);
        }
    }
    let _e471 = v_5;
    return (_e471 / 12f);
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

    let _e276 = (*p_6);
    let _e277 = camera_1;
    let _e281 = unnamed.cascadeView;
    depth = dot((_e276 - _e277.xyz), _e281.xyz);
    let _e286 = unnamed.cascadeView[3u];
    count_2 = i32(_e286);
    let _e290 = unnamed.cascadeSettings[3u];
    previous_1 = _e290;
    i_5 = 0i;
    loop {
        let _e291 = i_5;
        if (_e291 < 4i) {
            let _e293 = i_5;
            let _e294 = count_2;
            if (_e293 >= _e294) {
                break;
            }
            let _e296 = i_5;
            let _e299 = unnamed.cascadeSplits[_e296];
            split = _e299;
            let _e300 = depth;
            let _e301 = split;
            if (_e300 <= _e301) {
                let _e303 = i_5;
                param_55 = _e303;
                let _e304 = (*p_6);
                param_56 = _e304;
                let _e305 = (*n_8);
                param_57 = _e305;
                let _e306 = (*dpdx_1);
                param_58 = _e306;
                let _e307 = (*dpdy_1);
                param_59 = _e307;
                let _e308 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58), (&param_59));
                v_6 = _e308;
                let _e309 = split;
                let _e310 = previous_1;
                let _e314 = unnamed.cascadeSettings[0u];
                band = ((_e309 - _e310) * _e314);
                let _e316 = band;
                if (_e316 > 0f) {
                    let _e318 = split;
                    let _e319 = band;
                    let _e321 = split;
                    let _e322 = depth;
                    local_12 = smoothstep((_e318 - _e319), _e321, _e322);
                } else {
                    local_12 = 0f;
                }
                let _e324 = local_12;
                f_4 = _e324;
                let _e325 = f_4;
                if (_e325 > 0f) {
                    let _e327 = v_6;
                    let _e328 = i_5;
                    let _e330 = count_2;
                    if ((_e328 + 1i) < _e330) {
                        let _e332 = i_5;
                        param_60 = (_e332 + 1i);
                        let _e334 = (*p_6);
                        param_61 = _e334;
                        let _e335 = (*n_8);
                        param_62 = _e335;
                        let _e336 = (*dpdx_1);
                        param_63 = _e336;
                        let _e337 = (*dpdy_1);
                        param_64 = _e337;
                        let _e338 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_60), (&param_61), (&param_62), (&param_63), (&param_64));
                        local_13 = _e338;
                    } else {
                        local_13 = 1f;
                    }
                    let _e339 = local_13;
                    let _e340 = f_4;
                    v_6 = mix(_e327, _e339, _e340);
                }
                let _e342 = v_6;
                return _e342;
            }
            let _e343 = split;
            previous_1 = _e343;
            continue;
        } else {
            break;
        }
        continuing {
            let _e344 = i_5;
            i_5 = (_e344 + 1i);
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

    let _e260 = (*p_7);
    let _e262 = (*p_7);
    edge_2 = min(_e260.xy, (vec2(1f) - _e262.xy));
    let _e268 = edge_2[0u];
    let _e270 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e268, _e270));
    let _e273 = fade;
    let _e274 = (_e273 == 0f);
    phi_458_ = _e274;
    if !(_e274) {
        let _e277 = (*p_7)[2u];
        phi_458_ = (_e277 < 0f);
    }
    let _e280 = phi_458_;
    phi_465_ = _e280;
    if !(_e280) {
        let _e283 = (*p_7)[2u];
        phi_465_ = (_e283 > 1f);
    }
    let _e286 = phi_465_;
    if _e286 {
        return 1f;
    }
    let _e287 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e287)));
    let _e293 = (*p_7)[2u];
    z_2 = (_e293 - 0.00024f);
    let _e295 = z_2;
    let _e296 = (*p_7);
    let _e298 = textureSample(shadowMapTexture, shadowMapSampler, _e296.xy);
    v_7 = step(_e295, _e298.x);
    let _e301 = d_7;
    a_2 = (_e301 * vec2<f32>(0.53f, 1.23f));
    let _e303 = d_7;
    b_1 = (_e303 * vec2<f32>(1.23f, -0.53f));
    let _e305 = z_2;
    let _e306 = (*p_7);
    let _e308 = a_2;
    let _e310 = textureSample(shadowMapTexture, shadowMapSampler, (_e306.xy + _e308));
    let _e313 = z_2;
    let _e314 = (*p_7);
    let _e316 = a_2;
    let _e318 = textureSample(shadowMapTexture, shadowMapSampler, (_e314.xy - _e316));
    let _e322 = v_7;
    v_7 = (_e322 + (step(_e305, _e310.x) + step(_e313, _e318.x)));
    let _e324 = z_2;
    let _e325 = (*p_7);
    let _e327 = b_1;
    let _e329 = textureSample(shadowMapTexture, shadowMapSampler, (_e325.xy + _e327));
    let _e332 = z_2;
    let _e333 = (*p_7);
    let _e335 = b_1;
    let _e337 = textureSample(shadowMapTexture, shadowMapSampler, (_e333.xy - _e335));
    let _e341 = v_7;
    v_7 = (_e341 + (step(_e324, _e329.x) + step(_e332, _e337.x)));
    let _e343 = v_7;
    let _e345 = fade;
    return mix(1f, (_e343 * 0.2f), _e345);
}

fn hash21_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    var a_3: vec3<f32>;

    let _e254 = (*p_8);
    a_3 = fract((_e254.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e258 = a_3;
    let _e259 = a_3;
    let _e264 = a_3;
    a_3 = (_e264 + vec3(dot(_e258, (_e259.yzx + vec3(33.33f)))));
    let _e268 = a_3[0u];
    let _e270 = a_3[1u];
    let _e273 = a_3[2u];
    return fract(((_e268 + _e270) * _e273));
}

fn noise2_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_65: vec2<f32>;
    var param_66: vec2<f32>;
    var param_67: vec2<f32>;
    var param_68: vec2<f32>;

    let _e259 = (*p_9);
    q_5 = floor(_e259);
    let _e261 = (*p_9);
    f_5 = fract(_e261);
    let _e263 = f_5;
    let _e264 = f_5;
    let _e266 = f_5;
    f_5 = ((_e263 * _e264) * (vec2(3f) - (_e266 * 2f)));
    let _e271 = q_5;
    param_65 = _e271;
    let _e272 = hash21_u0028_vf2_u003b((&param_65));
    let _e273 = q_5;
    param_66 = (_e273 + vec2<f32>(1f, 0f));
    let _e275 = hash21_u0028_vf2_u003b((&param_66));
    let _e277 = f_5[0u];
    let _e279 = q_5;
    param_67 = (_e279 + vec2<f32>(0f, 1f));
    let _e281 = hash21_u0028_vf2_u003b((&param_67));
    let _e282 = q_5;
    param_68 = (_e282 + vec2<f32>(1f, 1f));
    let _e284 = hash21_u0028_vf2_u003b((&param_68));
    let _e286 = f_5[0u];
    let _e289 = f_5[1u];
    return mix(mix(_e272, _e275, _e277), mix(_e281, _e284, _e286), _e289);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_10: vec2<f32>;
    var n_9: f32;
    var param_69: vec2<f32>;
    var param_70: vec2<f32>;
    var param_71: vec2<f32>;

    let _e261 = (*xz);
    let _e262 = (*motion);
    let _e264 = (*time);
    let _e268 = (*motion)[2u];
    p_10 = ((_e261 - (_e262.xy * _e264)) / vec2(_e268));
    let _e271 = p_10;
    param_69 = _e271;
    let _e272 = noise2_u0028_vf2_u003b((&param_69));
    let _e274 = p_10;
    param_70 = ((_e274 * 2.03f) + vec2(7.1f));
    let _e278 = noise2_u0028_vf2_u003b((&param_70));
    let _e281 = p_10;
    param_71 = ((_e281 * 4.11f) + vec2(2.3f));
    let _e285 = noise2_u0028_vf2_u003b((&param_71));
    n_9 = (((0.5f * _e272) + (0.3f * _e278)) + (0.2f * _e285));
    let _e289 = (*layer_2)[2u];
    let _e293 = (*layer_2)[2u];
    let _e296 = n_9;
    return smoothstep(((1f - _e289) - 0.12f), ((1f - _e293) + 0.12f), _e296);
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

    let _e264 = (*layer_3)[1u];
    let _e265 = (_e264 <= 0f);
    phi_1280_ = _e265;
    if !(_e265) {
        let _e268 = (*motion_1)[3u];
        phi_1280_ = (_e268 <= 0f);
    }
    let _e271 = phi_1280_;
    phi_1287_ = _e271;
    if !(_e271) {
        let _e274 = (*l_3)[1u];
        phi_1287_ = (_e274 <= 0.01f);
    }
    let _e277 = phi_1287_;
    if _e277 {
        return 1f;
    }
    let _e279 = (*layer_3)[0u];
    let _e281 = (*layer_3)[1u];
    let _e285 = (*p_11)[1u];
    let _e288 = (*l_3)[1u];
    t_2 = (((_e279 + (0.5f * _e281)) - _e285) / _e288);
    let _e290 = t_2;
    if (_e290 <= 0f) {
        return 1f;
    }
    let _e292 = (*p_11);
    let _e294 = (*l_3);
    let _e296 = t_2;
    param_72 = (_e292.xz + (_e294.xz * _e296));
    let _e299 = (*time_1);
    param_73 = _e299;
    let _e300 = (*layer_3);
    param_74 = _e300;
    let _e301 = (*motion_1);
    param_75 = _e301;
    let _e302 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_72), (&param_73), (&param_74), (&param_75));
    let _e304 = (*layer_3)[3u];
    let _e307 = (*layer_3)[1u];
    let _e311 = (*l_3)[1u];
    depth_1 = ((((_e302 * _e304) * _e307) * 0.6f) / _e311);
    let _e313 = depth_1;
    let _e317 = (*motion_1)[3u];
    return mix(1f, exp(-(_e313)), _e317);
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

    let _e272 = sun_1;
    let _e275 = world_1;
    param_76 = _e275;
    param_77 = normalize(_e272.xyz);
    let _e277 = camera_1[3u];
    param_78 = _e277;
    let _e279 = unnamed.cloudLayer;
    param_79 = _e279;
    let _e281 = unnamed.cloudMotion;
    param_80 = _e281;
    let _e282 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_76), (&param_77), (&param_78), (&param_79), (&param_80));
    clouds = _e282;
    let _e285 = unnamed.cascadeView[3u];
    if (_e285 < 0.5f) {
        let _e287 = shadowCoord_1;
        param_81 = _e287;
        let _e288 = visibility_u0028_vf3_u003b((&param_81));
        let _e289 = clouds;
        return (_e288 * _e289);
    }
    let _e291 = sun_1;
    l_4 = normalize(_e291.xyz);
    let _e294 = (*n_10);
    let _e295 = l_4;
    if (dot(_e294, _e295) < 0f) {
        let _e298 = (*n_10);
        local_14 = -(_e298);
    } else {
        let _e300 = (*n_10);
        local_14 = _e300;
    }
    let _e301 = local_14;
    b_2 = _e301;
    let _e302 = world_1;
    param_82 = _e302;
    let _e303 = b_2;
    param_83 = _e303;
    let _e304 = (*dpdx_2);
    param_84 = _e304;
    let _e305 = (*dpdy_2);
    param_85 = _e305;
    let _e306 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85));
    let _e307 = world_1;
    param_86 = _e307;
    let _e308 = b_2;
    param_87 = _e308;
    let _e309 = l_4;
    param_88 = _e309;
    let _e310 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_86), (&param_87), (&param_88));
    let _e312 = clouds;
    return ((_e306 * _e310) * _e312);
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
        let _e268 = layer_4;
        if (_e268 < 2i) {
            let _e270 = (*xz_1);
            let _e272 = layer_4;
            let _e275 = layer_4;
            p_12 = ((_e270 * 3.1f) + vec2<f32>((f32(_e272) * 17.3f), (f32(_e275) * 7.9f)));
            let _e280 = p_12;
            cell = floor(_e280);
            let _e282 = cell;
            let _e283 = layer_4;
            param_89 = (_e282 + vec2((f32(_e283) * 31f)));
            let _e288 = hash21_u0028_vf2_u003b((&param_89));
            seed = _e288;
            let _e289 = cell;
            let _e292 = seed;
            let _e293 = cell;
            param_90 = (_e293 + vec2(5.7f));
            let _e296 = hash21_u0028_vf2_u003b((&param_90));
            center_1 = ((_e289 + vec2(0.25f)) + (vec2<f32>(_e292, _e296) * 0.5f));
            let _e300 = (*time_2);
            let _e302 = seed;
            age = fract(((_e300 * 1.1f) + (_e302 * 7.3f)));
            let _e306 = p_12;
            let _e307 = center_1;
            d_8 = (_e306 - _e307);
            let _e309 = d_8;
            r_3 = length(_e309);
            let _e311 = r_3;
            let _e312 = age;
            ring = (_e311 - (_e312 * 0.45f));
            let _e315 = ring;
            let _e318 = ring;
            let _e320 = ring;
            let _e325 = age;
            wave = ((sin((_e315 * 42f)) * exp(((-(_e318) * _e320) * 160f))) * (1f - _e325));
            let _e328 = r_3;
            if (_e328 > 0.0001f) {
                let _e330 = d_8;
                let _e331 = r_3;
                let _e334 = wave;
                local_15 = ((_e330 / vec2(_e331)) * _e334);
            } else {
                local_15 = vec2<f32>(0f, 0f);
            }
            let _e336 = local_15;
            let _e337 = slope_1;
            slope_1 = (_e337 + _e336);
            continue;
        } else {
            break;
        }
        continuing {
            let _e339 = layer_4;
            layer_4 = (_e339 + 1i);
        }
    }
    let _e341 = slope_1;
    return (_e341 * 0.5f);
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

    let _e278 = world_1;
    param_91 = _e278;
    let _e279 = shelterCover_u0028_vf3_u003b((&param_91));
    cover_1 = _e279;
    let _e283 = unnamed.weatherData[0i][0u];
    let _e287 = unnamed.weatherData[1i][0u];
    let _e288 = cover_1;
    wet = mix(_e283, _e287, _e288);
    let _e293 = unnamed.weatherData[0i][2u];
    let _e297 = unnamed.weatherData[1i][1u];
    let _e298 = cover_1;
    snow = mix(_e293, _e297, _e298);
    let _e303 = unnamed.weatherData[0i][1u];
    let _e304 = cover_1;
    puddles = (_e303 * (1f - _e304));
    let _e310 = unnamed.weatherData[0i][3u];
    let _e311 = cover_1;
    rain = (_e310 * (1f - _e311));
    let _e315 = (*geometric)[1u];
    up = clamp(_e315, 0f, 1f);
    let _e317 = world_1;
    let _e322 = unnamed.weatherData[2i][3u];
    xz_2 = (_e317.xz / vec2(max(_e322, 0.001f)));
    let _e326 = xz_2;
    param_92 = _e326;
    let _e327 = noise2_u0028_vf2_u003b((&param_92));
    let _e329 = xz_2;
    param_93 = ((_e329 * 2.7f) + vec2(3.1f));
    let _e333 = noise2_u0028_vf2_u003b((&param_93));
    let _e336 = xz_2;
    param_94 = ((_e336 * 7.3f) + vec2(1.7f));
    let _e340 = noise2_u0028_vf2_u003b((&param_94));
    pattern = (((0.62f * _e327) + (0.26f * _e333)) + (0.12f * _e340));
    let _e343 = wet;
    if (_e343 > 0f) {
        let _e345 = wet;
        let _e346 = up;
        let _e350 = pattern;
        w_1 = ((_e345 * (0.45f + (0.55f * _e346))) * (0.85f + (0.3f * _e350)));
        let _e354 = w_1;
        w_1 = clamp(_e354, 0f, 1f);
        let _e356 = w_1;
        let _e358 = (*metallic_3);
        let _e362 = (*base_4);
        (*base_4) = (_e362 * (1f - ((0.5f * _e356) * (1f - _e358))));
        let _e364 = (*roughness_6);
        let _e365 = (*roughness_6);
        let _e367 = w_1;
        (*roughness_6) = mix(_e364, min(_e365, 0.12f), _e367);
    }
    let _e369 = puddles;
    let _e371 = up;
    if ((_e369 > 0f) && (_e371 > 0.9f)) {
        let _e374 = puddles;
        let _e377 = puddles;
        let _e380 = pattern;
        let _e383 = up;
        water = (smoothstep(((1f - _e374) - 0.04f), ((1f - _e377) + 0.04f), (1f - _e380)) * smoothstep(0.9f, 0.97f, _e383));
        let _e386 = water;
        let _e388 = (*metallic_3);
        let _e392 = (*base_4);
        (*base_4) = (_e392 * (1f - ((0.35f * _e386) * (1f - _e388))));
        let _e394 = (*metallic_3);
        let _e395 = water;
        (*metallic_3) = mix(_e394, 0f, _e395);
        let _e397 = (*roughness_6);
        let _e398 = water;
        (*roughness_6) = mix(_e397, 0.02f, _e398);
        let _e400 = (*ao_2);
        let _e401 = water;
        (*ao_2) = mix(_e400, 1f, _e401);
        let _e403 = rain;
        if (_e403 > 0f) {
            let _e405 = rain;
            let _e406 = world_1;
            param_95 = _e406.xz;
            let _e409 = camera_1[3u];
            param_96 = _e409;
            let _e410 = ripples_u0028_vf2_u003b_f1_u003b((&param_95), (&param_96));
            local_16 = (_e410 * _e405);
        } else {
            local_16 = vec2<f32>(0f, 0f);
        }
        let _e412 = local_16;
        slope_2 = _e412;
        let _e413 = (*n_11);
        let _e415 = slope_2[0u];
        let _e418 = slope_2[1u];
        let _e422 = water;
        (*n_11) = normalize(mix(_e413, normalize(vec3<f32>(-(_e415), 1f, -(_e418))), vec3(_e422)));
    }
    let _e426 = snow;
    if (_e426 > 0f) {
        let _e428 = up;
        let _e430 = snow;
        let _e433 = snow;
        let _e436 = pattern;
        let _e439 = world_1;
        param_97 = (_e439.xz * 9.1f);
        let _e442 = noise2_u0028_vf2_u003b((&param_97));
        lying = (smoothstep(0.35f, 0.8f, _e428) * smoothstep(((1f - _e430) - 0.1f), ((1f - _e433) + 0.1f), ((1f - (0.5f * _e436)) - (0.5f * _e442))));
        let _e447 = (*base_4);
        let _e448 = lying;
        (*base_4) = mix(_e447, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e448));
        let _e451 = (*metallic_3);
        let _e452 = lying;
        (*metallic_3) = mix(_e451, 0f, _e452);
        let _e454 = (*roughness_6);
        let _e455 = lying;
        (*roughness_6) = mix(_e454, 0.7f, _e455);
        let _e457 = (*ao_2);
        let _e458 = lying;
        (*ao_2) = mix(_e457, 1f, _e458);
        let _e460 = (*n_11);
        let _e461 = (*geometric);
        let _e462 = lying;
        (*n_11) = normalize(mix(_e460, _e461, vec3(_e462)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e252 = gl_FrontFacing_1;
    let _e254 = mapRegion_1[3u];
    return (_e252 == ((i32(_e254) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_17: vec2<f32>;

    let _e255 = mapRegion_1[1u];
    let _e257 = (*bit);
    if ((i32(_e255) & _e257) != 0i) {
        let _e260 = coord_1;
        local_17 = _e260.zw;
    } else {
        let _e262 = coord_1;
        local_17 = _e262.xy;
    }
    let _e264 = local_17;
    return _e264;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e254 = mapRegion_1[0u];
    let _e256 = (*bit_1);
    return ((i32(_e254) & _e256) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_98: i32;
    var param_99: i32;
    var flags: i32;
    var mode: i32;
    var phi_330_: bool;
    var phi_344_: bool;

    let _e257 = baseFactor_1;
    let _e258 = albedo_1;
    base_5 = (_e257 * _e258);
    param_98 = 1i;
    let _e260 = hasMap_u0028_i1_u003b((&param_98));
    if _e260 {
        param_99 = 1i;
        let _e261 = mapUV_u0028_i1_u003b((&param_99));
        let _e262 = textureSample(baseMapTexture, baseMapSampler, _e261);
        let _e263 = base_5;
        base_5 = (_e263 * _e262);
    }
    let _e266 = mapRegion_1[3u];
    flags = i32(_e266);
    let _e268 = flags;
    mode = (_e268 & 3i);
    let _e270 = flags;
    let _e272 = ((_e270 & 4i) == 0i);
    phi_330_ = _e272;
    if _e272 {
        let _e273 = backFace_u0028_();
        phi_330_ = _e273;
    }
    let _e275 = phi_330_;
    if _e275 {
        discard;
    }
    let _e276 = mode;
    let _e277 = (_e276 == 1i);
    phi_344_ = _e277;
    if _e277 {
        let _e279 = base_5[3u];
        let _e281 = mapRegion_1[2u];
        phi_344_ = (_e279 < _e281);
    }
    let _e284 = phi_344_;
    if _e284 {
        discard;
    }
    let _e285 = mode;
    if (_e285 != 2i) {
        base_5[3u] = 1f;
    }
    let _e288 = base_5;
    return _e288;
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

    let _e269 = world_1;
    let _e270 = dpdx(_e269);
    dx = _e270;
    let _e271 = world_1;
    let _e272 = dpdy(_e271);
    dy = _e272;
    param_100 = 2i;
    let _e273 = mapUV_u0028_i1_u003b((&param_100));
    normalUV = _e273;
    let _e274 = normalUV;
    let _e275 = dpdx(_e274);
    uvX = _e275;
    let _e276 = normalUV;
    let _e277 = dpdy(_e276);
    uvY = _e277;
    let _e279 = uvX[0u];
    let _e281 = uvY[1u];
    let _e284 = uvX[1u];
    let _e286 = uvY[0u];
    det_1 = ((_e279 * _e281) - (_e284 * _e286));
    let _e289 = det_1;
    let _e290 = det_1;
    let _e292 = uvX;
    let _e293 = uvX;
    let _e296 = uvY;
    let _e297 = uvY;
    if ((_e289 * _e290) <= ((0.0000000001f * dot(_e292, _e293)) * dot(_e296, _e297))) {
        let _e301 = (*n_12);
        return _e301;
    }
    let _e302 = dx;
    let _e304 = uvY[1u];
    let _e306 = dy;
    let _e308 = uvX[1u];
    let _e311 = det_1;
    du = (((_e302 * _e304) - (_e306 * _e308)) * sign(_e311));
    let _e314 = dy;
    let _e316 = uvX[0u];
    let _e318 = dx;
    let _e320 = uvY[0u];
    let _e323 = det_1;
    dv = (((_e314 * _e316) - (_e318 * _e320)) * sign(_e323));
    let _e326 = du;
    let _e327 = (*n_12);
    let _e328 = (*n_12);
    let _e329 = du;
    tangent = (_e326 - (_e327 * dot(_e328, _e329)));
    let _e333 = tangent;
    let _e334 = tangent;
    let _e336 = du;
    let _e337 = du;
    if (dot(_e333, _e334) <= (0.0000000001f * dot(_e336, _e337))) {
        let _e341 = (*n_12);
        return _e341;
    }
    let _e342 = tangent;
    tangent = normalize(_e342);
    let _e344 = (*n_12);
    let _e345 = tangent;
    bitangent = cross(_e344, _e345);
    let _e347 = bitangent;
    let _e348 = dv;
    handedness = dot(_e347, _e348);
    let _e350 = handedness;
    let _e351 = handedness;
    let _e353 = dv;
    let _e354 = dv;
    if ((_e350 * _e351) <= (0.0000000001f * dot(_e353, _e354))) {
        let _e358 = (*n_12);
        return _e358;
    }
    let _e359 = (*sampleRGB);
    local_18 = ((_e359 * 2f) - vec3(1f));
    let _e364 = emissionNormal_1[3u];
    let _e365 = local_18;
    let _e367 = (_e365.xy * _e364);
    local_18[0u] = _e367.x;
    local_18[1u] = _e367.y;
    let _e372 = tangent;
    let _e374 = local_18[0u];
    let _e376 = bitangent;
    let _e377 = handedness;
    let _e381 = local_18[1u];
    let _e384 = (*n_12);
    let _e386 = local_18[2u];
    param_101 = (((_e372 * _e374) + ((_e376 * sign(_e377)) * _e381)) + (_e384 * _e386));
    let _e389 = (*n_12);
    param_102 = _e389;
    let _e390 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    return _e390;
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
    var phi_4390_: bool;

    let _e384 = emissionNormal_1;
    emission = _e384.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e386 = surfaceNormal_1;
    param_103 = _e386;
    param_104 = vec3<f32>(0f, 1f, 0f);
    let _e387 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    n_13 = _e387;
    let _e388 = world_1;
    let _e389 = dpdx(_e388);
    dpdx_3 = _e389;
    let _e390 = world_1;
    let _e391 = dpdy(_e390);
    dpdy_3 = _e391;
    param_105 = 2i;
    let _e392 = hasMap_u0028_i1_u003b((&param_105));
    if _e392 {
        param_106 = 2i;
        let _e393 = mapUV_u0028_i1_u003b((&param_106));
        let _e394 = textureSample(normalMapTexture, normalMapSampler, _e393);
        encoded = _e394.xyz;
        let _e397 = mapRegion_1[3u];
        if ((i32(_e397) & 16i) != 0i) {
            let _e401 = encoded;
            xy = ((_e401.xy * 2f) - vec2(1f));
            let _e406 = xy;
            let _e407 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e406, _e407))))));
        }
        let _e415 = n_13;
        param_107 = _e415;
        let _e416 = encoded;
        param_108 = _e416;
        let _e417 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_107), (&param_108));
        n_13 = _e417;
    }
    param_109 = 4i;
    let _e418 = hasMap_u0028_i1_u003b((&param_109));
    if _e418 {
        param_110 = 4i;
        let _e419 = mapUV_u0028_i1_u003b((&param_110));
        let _e420 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e419);
        let _e421 = _e420.yz;
        orm[1u] = _e421.x;
        orm[2u] = _e421.y;
    }
    param_111 = 8i;
    let _e426 = hasMap_u0028_i1_u003b((&param_111));
    if _e426 {
        param_112 = 8i;
        let _e427 = mapUV_u0028_i1_u003b((&param_112));
        let _e428 = textureSample(occlusionMapTexture, occlusionMapSampler, _e427);
        orm[0u] = _e428.x;
    }
    param_113 = 16i;
    let _e431 = hasMap_u0028_i1_u003b((&param_113));
    if _e431 {
        param_114 = 16i;
        let _e432 = mapUV_u0028_i1_u003b((&param_114));
        let _e433 = textureSample(emissiveMapTexture, emissiveMapSampler, _e432);
        let _e435 = emission;
        emission = (_e435 * _e433.xyz);
    }
    let _e437 = mappedBase_u0028_();
    base_6 = _e437;
    let _e438 = backFace_u0028_();
    if _e438 {
        let _e439 = n_13;
        n_13 = -(_e439);
    }
    let _e442 = metalRoughOcclusion_1[0u];
    let _e444 = orm[2u];
    metallic_4 = clamp((_e442 * _e444), 0f, 1f);
    let _e448 = metalRoughOcclusion_1[1u];
    let _e450 = orm[1u];
    roughness_7 = clamp((_e448 * _e450), 0.045f, 1f);
    let _e454 = orm[0u];
    let _e456 = metalRoughOcclusion_1[2u];
    ao_3 = mix(1f, _e454, _e456);
    let _e461 = unnamed.weatherData[1i][3u];
    let _e462 = (_e461 > 0f);
    phi_4390_ = _e462;
    if !(_e462) {
        let _e466 = unnamed.weatherData[0i];
        let _e469 = unnamed.weatherData[0i];
        let _e474 = unnamed.weatherData[1i][0u];
        let _e479 = unnamed.weatherData[1i][1u];
        phi_4390_ = (((dot(_e466, _e469) + _e474) + _e479) > 0f);
    }
    let _e483 = phi_4390_;
    if _e483 {
        let _e484 = base_6;
        b_3 = _e484.xyz;
        let _e486 = surfaceNormal_1;
        param_115 = _e486;
        param_116 = vec3<f32>(0f, 1f, 0f);
        let _e487 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_115), (&param_116));
        let _e488 = b_3;
        param_117 = _e488;
        let _e489 = metallic_4;
        param_118 = _e489;
        let _e490 = roughness_7;
        param_119 = _e490;
        let _e491 = ao_3;
        param_120 = _e491;
        let _e492 = n_13;
        param_121 = _e492;
        param_122 = _e487;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
        let _e493 = param_117;
        b_3 = _e493;
        let _e494 = param_118;
        metallic_4 = _e494;
        let _e495 = param_119;
        roughness_7 = _e495;
        let _e496 = param_120;
        ao_3 = _e496;
        let _e497 = param_121;
        n_13 = _e497;
        let _e498 = b_3;
        base_6[0u] = _e498.x;
        base_6[1u] = _e498.y;
        base_6[2u] = _e498.z;
    }
    let _e508 = unnamed.localLights[2i][3u];
    if (_e508 > 0.5f) {
        let _e511 = metalRoughOcclusion_1[3u];
        let _e513 = metallic_4;
        local_19 = (clamp(_e511, 0f, 1f) * (1f - _e513));
    } else {
        local_19 = 0f;
    }
    let _e516 = local_19;
    transmittedFraction = _e516;
    let _e517 = base_6;
    let _e519 = transmittedFraction;
    shadedBase = (_e517.xyz * (1f - _e519));
    let _e522 = camera_1;
    let _e524 = world_1;
    param_123 = (_e522.xyz - _e524);
    let _e526 = n_13;
    param_124 = _e526;
    let _e527 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_123), (&param_124));
    v_8 = _e527;
    let _e528 = sun_1;
    param_125 = _e528.xyz;
    param_126 = vec3<f32>(0f, 0f, 0f);
    let _e530 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    l_5 = _e530;
    let _e531 = surfaceNormal_1;
    param_127 = _e531;
    let _e532 = n_13;
    param_128 = _e532;
    let _e533 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    param_129 = _e533;
    let _e534 = dpdx_3;
    param_130 = _e534;
    let _e535 = dpdy_3;
    param_131 = _e535;
    let _e536 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131));
    shadow_1 = _e536;
    let _e537 = shadedBase;
    param_132 = _e537;
    let _e538 = metallic_4;
    param_133 = _e538;
    let _e539 = roughness_7;
    param_134 = _e539;
    let _e540 = n_13;
    param_135 = _e540;
    let _e541 = v_8;
    param_136 = _e541;
    let _e542 = l_5;
    param_137 = _e542;
    let _e543 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_132), (&param_133), (&param_134), (&param_135), (&param_136), (&param_137));
    let _e544 = shadow_1;
    direct_1 = (_e543 * _e544);
    first_1 = 0i;
    count_3 = 0i;
    let _e549 = unnamed.localLights[0i][0u];
    if (_e549 > 0.5f) {
        let _e553 = unnamed.localLights[1i];
        grid_3 = _e553;
        let _e556 = unnamed.localLights[2i];
        slices = _e556;
        let _e557 = screenPosition_1;
        let _e560 = screenPosition_1[2u];
        ndc_6 = (_e557.xy / vec2(_e560));
        let _e563 = ndc_6;
        let _e567 = grid_3;
        let _e571 = grid_3;
        tile_1 = vec2<i32>(clamp(floor((((_e563 * 0.5f) + vec2(0.5f)) * _e567.xy)), vec2<f32>(0f, 0f), (_e571.xy - vec2(1f))));
        let _e577 = world_1;
        let _e578 = camera_1;
        range = length((_e577 - _e578.xyz));
        let _e582 = range;
        let _e584 = slices[0u];
        if (_e582 <= _e584) {
            local_20 = 0i;
        } else {
            let _e586 = range;
            let _e588 = slices[0u];
            let _e592 = slices[1u];
            local_20 = i32(floor((log((_e586 / _e588)) * _e592)));
        }
        let _e596 = local_20;
        slice = _e596;
        let _e597 = slice;
        let _e599 = grid_3[2u];
        if (_e597 < i32(_e599)) {
            let _e602 = slice;
            let _e604 = grid_3[1u];
            let _e608 = tile_1[1u];
            let _e611 = grid_3[0u];
            let _e615 = tile_1[0u];
            cluster = ((((_e602 * i32(_e604)) + _e608) * i32(_e611)) + _e615);
            let _e618 = grid_3[3u];
            let _e620 = cluster;
            param_138 = (i32(_e618) + (_e620 / 2i));
            let _e623 = lightTexel_u0028_i1_u003b((&param_138));
            ranges = _e623;
            let _e624 = cluster;
            if ((_e624 & 1i) == 0i) {
                let _e627 = ranges;
                local_21 = _e627.xy;
            } else {
                let _e629 = ranges;
                local_21 = _e629.zw;
            }
            let _e631 = local_21;
            entry_1 = _e631;
            let _e633 = entry_1[0u];
            first_1 = i32(_e633);
            let _e636 = entry_1[1u];
            count_3 = i32(_e636);
        }
    }
    k_4 = 0i;
    loop {
        let _e638 = k_4;
        let _e639 = count_3;
        if (_e638 < _e639) {
            let _e641 = first_1;
            let _e642 = k_4;
            item = (_e641 + _e642);
            let _e647 = unnamed.localLights[2i][2u];
            let _e649 = item;
            param_139 = (i32(_e647) + (_e649 / 4i));
            let _e652 = lightTexel_u0028_i1_u003b((&param_139));
            let _e653 = item;
            let _e654 = (_e653 & 3i);
            i_6 = i32(select(select(select(_e652[0i], _e652[1i], (1i == _e654)), _e652[2i], (2i == _e654)), _e652[3i], (3i == _e654)));
            let _e670 = i_6;
            offset_1 = (4i * _e670);
            let _e672 = offset_1;
            param_140 = _e672;
            let _e673 = lightTexel_u0028_i1_u003b((&param_140));
            source = _e673;
            let _e674 = offset_1;
            param_141 = (_e674 + 1i);
            let _e676 = lightTexel_u0028_i1_u003b((&param_141));
            intensity_1 = _e676;
            let _e677 = intensity_1;
            if !(any((_e677.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e682 = source;
            let _e684 = world_1;
            delta = (_e682.xyz - _e684);
            let _e686 = delta;
            let _e687 = delta;
            d2_ = dot(_e686, _e687);
            let _e690 = source[3u];
            let _e692 = source[3u];
            r2_ = (_e690 * _e692);
            let _e694 = d2_;
            let _e696 = d2_;
            let _e697 = r2_;
            if ((_e694 <= 0.00000000000000000001f) || (_e696 >= _e697)) {
                continue;
            }
            let _e700 = delta;
            let _e701 = d2_;
            toward = (_e700 * inverseSqrt(_e701));
            let _e704 = n_13;
            let _e705 = toward;
            if (dot(_e704, _e705) <= 0f) {
                continue;
            }
            let _e708 = d2_;
            let _e709 = r2_;
            ratio = (_e708 / _e709);
            let _e711 = ratio;
            let _e712 = ratio;
            cutoff = max(0f, (1f - (_e711 * _e712)));
            let _e716 = cutoff;
            let _e717 = cutoff;
            let _e719 = d2_;
            attenuation = ((_e716 * _e717) / max(_e719, 0.0001f));
            let _e723 = intensity_1[3u];
            spot_1 = (_e723 > 0.5f);
            let _e725 = offset_1;
            param_142 = (_e725 + 2i);
            let _e727 = lightTexel_u0028_i1_u003b((&param_142));
            cone = _e727;
            let _e728 = offset_1;
            param_143 = (_e728 + 3i);
            let _e730 = lightTexel_u0028_i1_u003b((&param_143));
            settings_1 = _e730;
            let _e731 = spot_1;
            if _e731 {
                let _e732 = cone;
                let _e734 = toward;
                angle = dot(_e732.xyz, -(_e734));
                let _e737 = angle;
                let _e739 = cone[3u];
                if (_e737 <= _e739) {
                    continue;
                }
                let _e742 = settings_1[0u];
                let _e744 = cone[3u];
                if (_e742 > _e744) {
                    let _e747 = cone[3u];
                    let _e749 = settings_1[0u];
                    let _e750 = angle;
                    let _e752 = attenuation;
                    attenuation = (_e752 * smoothstep(_e747, _e749, _e750));
                }
            }
            let _e755 = settings_1[1u];
            if (_e755 > 0.5f) {
                let _e758 = settings_1[1u];
                let _e761 = d2_;
                param_144 = (i32(_e758) - 1i);
                let _e763 = spot_1;
                param_145 = _e763;
                let _e764 = source;
                param_146 = _e764.xyz;
                let _e766 = toward;
                param_147 = _e766;
                param_148 = sqrt(_e761);
                let _e768 = cone[3u];
                param_149 = _e768;
                let _e769 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                let _e770 = attenuation;
                attenuation = (_e770 * _e769);
            }
            let _e772 = shadedBase;
            param_150 = _e772;
            let _e773 = metallic_4;
            param_151 = _e773;
            let _e774 = roughness_7;
            param_152 = _e774;
            let _e775 = n_13;
            param_153 = _e775;
            let _e776 = v_8;
            param_154 = _e776;
            let _e777 = toward;
            param_155 = _e777;
            let _e778 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
            let _e779 = intensity_1;
            let _e782 = attenuation;
            let _e785 = direct_1;
            direct_1 = (_e785 + ((_e778 * _e779.xyz) * (_e782 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e787 = k_4;
            k_4 = (_e787 + 1i);
        }
    }
    let _e789 = shadedBase;
    param_156 = _e789;
    let _e790 = metallic_4;
    param_157 = _e790;
    let _e791 = roughness_7;
    param_158 = _e791;
    let _e792 = ao_3;
    param_159 = _e792;
    let _e793 = n_13;
    param_160 = _e793;
    let _e794 = v_8;
    param_161 = _e794;
    let _e795 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159), (&param_160), (&param_161), (&param_162));
    let _e796 = param_162;
    reflection_2 = _e796;
    ambient_1 = _e795;
    let _e797 = shadedBase;
    param_163 = _e797;
    let _e798 = metallic_4;
    param_164 = _e798;
    let _e799 = ao_3;
    param_165 = _e799;
    let _e800 = n_13;
    param_166 = _e800;
    let _e801 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166));
    flash_1 = _e801;
    let _e802 = debugView_u0028_();
    view_1 = _e802;
    let _e803 = view_1;
    if (_e803 != 0i) {
        let _e805 = direct_1;
        let _e806 = flash_1;
        let _e809 = sun_1[3u];
        let _e811 = ambient_1;
        let _e812 = reflection_2;
        let _e815 = sun_1[3u];
        let _e817 = reflection_2;
        let _e819 = sun_1[3u];
        let _e821 = view_1;
        param_167 = _e821;
        let _e822 = base_6;
        param_168 = _e822.xyz;
        let _e824 = n_13;
        param_169 = _e824;
        let _e825 = roughness_7;
        param_170 = _e825;
        param_171 = ((_e805 + _e806) * _e809);
        param_172 = ((_e811 - _e812) * _e815);
        param_173 = (_e817 * _e819);
        let _e826 = shadow_1;
        param_174 = _e826;
        let _e827 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174));
        return _e827;
    }
    let _e828 = flash_1;
    let _e829 = ambient_1;
    ambient_1 = (_e829 + _e828);
    let _e831 = direct_1;
    let _e832 = ambient_1;
    let _e834 = emission;
    param_175 = ((_e831 + _e832) + _e834);
    let _e836 = applyHaze_u0028_vf3_u003b((&param_175));
    let _e838 = sun_1[3u];
    radiance = (_e836 * _e838);
    let _e840 = transmittedFraction;
    if (_e840 > 0f) {
        let _e842 = n_13;
        let _e843 = v_8;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e842, _e843), 0f, 1f)), 5f)));
        let _e850 = n_13;
        param_176 = _e850;
        let _e851 = v_8;
        param_177 = _e851;
        let _e852 = roughness_7;
        param_178 = _e852;
        let _e853 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
        let _e854 = base_6;
        let _e857 = transmittedFraction;
        let _e858 = fresnelLoss;
        let _e862 = radiance;
        radiance = (_e862 + ((_e853 * _e854.xyz) * (_e857 * (1f - _e858))));
    }
    let _e865 = surfaceMode_1[1u];
    if (_e865 > 0.5f) {
        let _e867 = radiance;
        let _e870 = clamp(_e867, vec3(0f), vec3(65504f));
        let _e872 = base_6[3u];
        return vec4<f32>(_e870.x, _e870.y, _e870.z, _e872);
    }
    let _e877 = radiance;
    param_179 = _e877;
    let _e878 = linearToSrgb_u0028_vf3_u003b((&param_179));
    let _e880 = base_6[3u];
    return vec4<f32>(_e878.x, _e878.y, _e878.z, _e880);
}

fn main_1() {
    let _e252 = physicalColor_u0028_();
    pixel = _e252;
    let _e253 = debugView_u0028_();
    if (_e253 == 0i) {
        let _e255 = softEdge_u0028_();
        let _e257 = pixel[3u];
        pixel[3u] = (_e257 * _e255);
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
