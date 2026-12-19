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

    let _e273 = screenPosition_1[3u];
    reach = _e273;
    let _e274 = reach;
    if (_e274 <= 0f) {
        return 1f;
    }
    let _e276 = screenPosition_1;
    let _e279 = screenPosition_1[2u];
    ndc = (_e276.xy / vec2(_e279));
    let _e282 = ndc;
    uv = ((_e282 * 0.5f) + vec2(0.5f));
    let _e287 = uv[1u];
    uv[1u] = (1f - _e287);
    let _e290 = uv;
    let _e291 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e290, 0f);
    d = _e291.x;
    let _e293 = d;
    if (_e293 >= 0.9999998f) {
        return 1f;
    }
    let _e296 = unnamed.cameraInverse;
    let _e297 = ndc;
    let _e298 = d;
    hit = (_e296 * vec4<f32>(_e297.x, _e297.y, _e298, 1f));
    let _e304 = hit[3u];
    let _e305 = hit;
    let _e308 = (_e305.xyz / vec3(_e304));
    hit[0u] = _e308.x;
    hit[1u] = _e308.y;
    hit[2u] = _e308.z;
    let _e315 = hit;
    let _e317 = world_1;
    behind = (_e315.xyz - _e317);
    let _e319 = behind;
    let _e320 = world_1;
    let _e321 = camera_1;
    if (dot(_e319, (_e320 - _e321.xyz)) > 0f) {
        let _e326 = behind;
        local = length(_e326);
    } else {
        local = 0f;
    }
    let _e328 = local;
    gap = _e328;
    let _e329 = reach;
    let _e330 = gap;
    return smoothstep(0f, _e329, _e330);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e265 = mapRegion_1[3u];
    return ((i32(_e265) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e265 = (*c);
    (*c) = clamp(_e265, vec3(0f), vec3(1f));
    let _e269 = (*c);
    let _e274 = (*c);
    let _e276 = (*c);
    return select(((pow(_e269, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e274 * 12.92f), (_e276 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e265 = (*c_1);
    let _e271 = (*c_1);
    let _e274 = (*c_1);
    return select(pow(((_e265 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e271 / vec3(12.92f)), (_e274 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_4123_: bool;

    let _e279 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e279));
    let _e282 = gl_FragCoord_1;
    let _e284 = size;
    uv_1 = (_e282.xy / _e284);
    let _e287 = surfaceMode_1[3u];
    if (_e287 > 0f) {
        let _e289 = (*v);
        let _e291 = (*n);
        let _e293 = surfaceMode_1[2u];
        ray = refract(-(_e289), _e291, (1f / max(_e293, 1f)));
        let _e298 = unnamed.cameraViewProjection;
        let _e299 = world_1;
        entry = (_e298 * vec4<f32>(_e299.x, _e299.y, _e299.z, 1f));
        let _e306 = unnamed.cameraViewProjection;
        let _e307 = world_1;
        let _e308 = ray;
        let _e310 = surfaceMode_1[3u];
        let _e312 = (_e307 + (_e308 * _e310));
        exitClip = (_e306 * vec4<f32>(_e312.x, _e312.y, _e312.z, 1f));
        let _e319 = entry[3u];
        let _e320 = (_e319 > 0f);
        phi_4123_ = _e320;
        if _e320 {
            let _e322 = exitClip[3u];
            phi_4123_ = (_e322 > 0f);
        }
        let _e325 = phi_4123_;
        if _e325 {
            let _e326 = exitClip;
            let _e329 = exitClip[3u];
            let _e332 = entry;
            let _e335 = entry[3u];
            screenShift = (((_e326.xy / vec2(_e329)) - (_e332.xy / vec2(_e335))) * 0.5f);
            let _e341 = screenShift[1u];
            screenShift[1u] = -(_e341);
            let _e344 = screenShift;
            let _e345 = uv_1;
            uv_1 = (_e345 + _e344);
        }
    }
    let _e347 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e347));
    let _e352 = uv_1;
    let _e353 = size;
    let _e356 = limit;
    let _e358 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e352, (vec2(0.5f) / _e353), _e356));
    c_2 = _e358.xyz;
    let _e360 = (*roughness);
    let _e361 = (*roughness);
    let _e365 = size[1u];
    blurTexels = (((_e360 * _e361) * 0.02f) * _e365);
    let _e367 = blurTexels;
    if (_e367 >= 1f) {
        let _e369 = blurTexels;
        let _e370 = size;
        step_ = (vec2(_e369) / _e370);
        let _e373 = uv_1;
        let _e375 = step_[0u];
        let _e377 = step_[1u];
        let _e380 = size;
        let _e383 = limit;
        let _e385 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e373 + vec2<f32>(_e375, _e377)), (vec2(0.5f) / _e380), _e383));
        let _e387 = c_2;
        c_2 = (_e387 + _e385.xyz);
        let _e389 = uv_1;
        let _e391 = step_[0u];
        let _e394 = step_[1u];
        let _e397 = size;
        let _e400 = limit;
        let _e402 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e389 + vec2<f32>(-(_e391), _e394)), (vec2(0.5f) / _e397), _e400));
        let _e404 = c_2;
        c_2 = (_e404 + _e402.xyz);
        let _e406 = uv_1;
        let _e408 = step_[0u];
        let _e410 = step_[1u];
        let _e414 = size;
        let _e417 = limit;
        let _e419 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e406 + vec2<f32>(_e408, -(_e410))), (vec2(0.5f) / _e414), _e417));
        let _e421 = c_2;
        c_2 = (_e421 + _e419.xyz);
        let _e423 = uv_1;
        let _e424 = step_;
        let _e426 = size;
        let _e429 = limit;
        let _e431 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e423 - _e424), (vec2(0.5f) / _e426), _e429));
        let _e433 = c_2;
        c_2 = (_e433 + _e431.xyz);
        let _e435 = c_2;
        c_2 = (_e435 * 0.2f);
    }
    let _e438 = surfaceMode_1[1u];
    if (_e438 > 0.5f) {
        let _e440 = c_2;
        local_1 = _e440;
    } else {
        let _e441 = c_2;
        param = _e441;
        let _e442 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e442;
    }
    let _e443 = local_1;
    return _e443;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e267 = sun_1;
    let _e269 = sun_1;
    if (dot(_e267.xyz, _e269.xyz) > 0.00000000000000000001f) {
        let _e273 = (*light);
        local_2 = (0.74f * (1f - pow(_e273, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e277 = local_2;
    away = _e277;
    let _e278 = fog_1;
    let _e280 = away;
    return mix(_e278.xyz, vec3<f32>(0.53f, 0.645f, 0.728f), vec3(_e280));
}

fn applyHaze_u0028_vf3_u003b(c_3: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_1: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e273 = fog_1[3u];
    if (_e273 <= 0f) {
        let _e275 = (*c_3);
        return _e275;
    }
    let _e276 = world_1;
    let _e277 = camera_1;
    path = (_e276 - _e277.xyz);
    let _e280 = path;
    dist = length(_e280);
    let _e282 = path;
    let _e283 = dist;
    let _e287 = sun_1;
    light_1 = max(0f, dot((_e282 / vec3(max(_e283, 0.001f))), _e287.xyz));
    let _e292 = fog_1[3u];
    let _e294 = dist;
    let _e299 = world_1[1u];
    air = (1f - exp(((-(_e292) * max(0f, (_e294 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e299 * 0.05f)), 0f, 1f))))));
    let _e308 = light_1;
    param_1 = _e308;
    let _e309 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e309;
    let _e310 = light_1;
    let _e313 = light_1;
    let _e318 = airColor;
    airColor = (_e318 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e310, 38f)) + (0.29f * pow(_e313, 7f)))));
    let _e320 = (*c_3);
    let _e321 = airColor;
    param_2 = _e321;
    let _e322 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e323 = air;
    return mix(_e320, _e322, vec3(_e323));
}

fn debugDraw_u0028_() -> i32 {
    let _e265 = mapRegion_1[3u];
    return (i32(_e265) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e278 = (*view);
    if (_e278 == 1i) {
        let _e280 = (*base);
        param_3 = _e280;
        let _e281 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e281;
    } else {
        let _e282 = (*view);
        if (_e282 == 2i) {
            let _e284 = (*n_1);
            c_4 = clamp(((_e284 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e291 = (*view);
            if (_e291 == 3i) {
                let _e293 = (*roughness_1);
                c_4 = vec3(_e293);
            } else {
                let _e295 = (*view);
                if (_e295 == 4i) {
                    let _e297 = world_1;
                    let _e298 = camera_1;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e297, _e298.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e307 = (*view);
                    if (_e307 == 5i) {
                        let _e309 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e309 + 1i)) * 10368889u) & 16777215u);
                        let _e314 = id;
                        let _e318 = id;
                        let _e323 = id;
                        c_4 = (vec3<f32>(f32((_e314 >> u32(16i))), f32(((_e318 >> u32(8i)) & 255u)), f32((_e323 & 255u))) / vec3(255f));
                    } else {
                        let _e329 = (*view);
                        if (_e329 == 6i) {
                            let _e331 = (*direct);
                            param_4 = _e331;
                            let _e332 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e332;
                        } else {
                            let _e333 = (*view);
                            if (_e333 == 7i) {
                                let _e335 = (*indirect);
                                param_5 = _e335;
                                let _e336 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e336;
                            } else {
                                let _e337 = (*view);
                                if (_e337 == 8i) {
                                    let _e339 = (*reflection);
                                    param_6 = _e339;
                                    let _e340 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e340;
                                } else {
                                    let _e341 = (*view);
                                    if (_e341 == 9i) {
                                        let _e343 = (*shadow);
                                        c_4 = vec3(_e343);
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
    let _e345 = c_4;
    return vec4<f32>(_e345.x, _e345.y, _e345.z, 1f);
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

    let _e278 = unnamed.weatherData[1i][3u];
    count = i32(_e278);
    let _e282 = unnamed.weatherData[2i];
    let _e287 = unnamed.weatherData[3i][3u];
    slant = (_e282.xy / vec2(max(_e287, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e291 = i;
        if (_e291 < 8i) {
            let _e293 = i;
            let _e294 = count;
            if (_e293 >= _e294) {
                break;
            }
            let _e296 = i;
            let _e301 = unnamed.weatherData[(4i + (2i * _e296))];
            lo = _e301.xyz;
            let _e303 = i;
            let _e308 = unnamed.weatherData[(5i + (2i * _e303))];
            hi = _e308.xyz;
            let _e311 = lo[1u];
            let _e313 = (*p)[1u];
            h = (_e311 - _e313);
            let _e315 = h;
            if (_e315 < 0f) {
                continue;
            }
            let _e317 = (*p);
            let _e319 = slant;
            let _e320 = h;
            q = (_e317.xz - (_e319 * _e320));
            let _e324 = q[0u];
            let _e326 = lo[0u];
            let _e329 = hi[0u];
            let _e331 = q[0u];
            let _e335 = q[1u];
            let _e337 = lo[2u];
            let _e340 = hi[2u];
            let _e342 = q[1u];
            inside = min(min((_e324 - _e326), (_e329 - _e331)), min((_e335 - _e337), (_e340 - _e342)));
            let _e346 = h;
            edge = (0.08f + (0.03f * _e346));
            let _e349 = cover;
            let _e350 = edge;
            let _e352 = edge;
            let _e353 = inside;
            cover = max(_e349, smoothstep(-(_e350), _e352, _e353));
            continue;
        } else {
            break;
        }
        continuing {
            let _e356 = i;
            i = (_e356 + 1i);
        }
    }
    let _e358 = cover;
    return _e358;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e274 = unnamed.weatherData[1i][2u];
    flash = _e274;
    let _e275 = flash;
    if (NO_WEATHER || (_e275 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e278 = world_1;
    param_7 = _e278;
    let _e279 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e279));
    let _e282 = flash;
    let _e283 = open;
    let _e287 = unnamed.weatherData[3i];
    let _e290 = (*base_1);
    let _e292 = (*metallic);
    let _e295 = (*ao);
    let _e298 = (*n_2)[1u];
    return (((((_e287.xyz * (_e282 * _e283)) * _e290) * (1f - _e292)) * _e295) * (0.35f + (0.65f * max(_e298, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e266 = (*uv_2);
    let _e267 = (*pitch);
    let _e272 = (*pitch);
    return ((vec2(1f) + (_e266 * (_e267 - 2f))) / vec2(_e272));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_1977_: bool;

    let _e266 = (*ray_1);
    a = abs(_e266);
    let _e269 = a[0u];
    let _e271 = a[1u];
    let _e272 = (_e269 >= _e271);
    phi_1977_ = _e272;
    if _e272 {
        let _e274 = a[0u];
        let _e276 = a[2u];
        phi_1977_ = (_e274 >= _e276);
    }
    let _e279 = phi_1977_;
    if _e279 {
        let _e281 = (*ray_1)[0u];
        return select(1i, 0i, (_e281 >= 0f));
    }
    let _e285 = a[1u];
    let _e287 = a[2u];
    if (_e285 >= _e287) {
        let _e290 = (*ray_1)[1u];
        return select(3i, 2i, (_e290 >= 0f));
    }
    let _e294 = (*ray_1)[2u];
    return select(5i, 4i, (_e294 >= 0f));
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

    let _e274 = (*d_1);
    param_8 = _e274;
    let _e275 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e275;
    let _e276 = face;
    if (_e276 < 2i) {
        let _e278 = face;
        if (_e278 == 0i) {
            let _e281 = (*d_1)[2u];
            local_3 = -(_e281);
        } else {
            let _e284 = (*d_1)[2u];
            local_3 = _e284;
        }
        let _e285 = local_3;
        let _e287 = (*d_1)[1u];
        let _e291 = (*d_1)[0u];
        st = (vec2<f32>(_e285, -(_e287)) / vec2(abs(_e291)));
    } else {
        let _e295 = face;
        if (_e295 < 4i) {
            let _e298 = (*d_1)[0u];
            let _e299 = face;
            if (_e299 == 2i) {
                let _e302 = (*d_1)[2u];
                local_4 = _e302;
            } else {
                let _e304 = (*d_1)[2u];
                local_4 = -(_e304);
            }
            let _e306 = local_4;
            let _e309 = (*d_1)[1u];
            st = (vec2<f32>(_e298, _e306) / vec2(abs(_e309)));
        } else {
            let _e313 = face;
            if (_e313 == 4i) {
                let _e316 = (*d_1)[0u];
                local_5 = _e316;
            } else {
                let _e318 = (*d_1)[0u];
                local_5 = -(_e318);
            }
            let _e320 = local_5;
            let _e322 = (*d_1)[1u];
            let _e326 = (*d_1)[2u];
            st = (vec2<f32>(_e320, -(_e322)) / vec2(abs(_e326)));
        }
    }
    let _e330 = face;
    let _e333 = st;
    param_9 = ((_e333 * 0.5f) + vec2(0.5f));
    let _e337 = (*pitch_1);
    param_10 = _e337;
    let _e338 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e330), 0f) + _e338);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e273 = unnamed.localLights[0i][2u];
    c_5 = _e273;
    let _e277 = unnamed.localLights[0i][3u];
    s = _e277;
    let _e278 = c_5;
    let _e280 = (*direction)[0u];
    let _e282 = s;
    let _e284 = (*direction)[2u];
    let _e288 = (*direction)[1u];
    let _e289 = s;
    let _e291 = (*direction)[0u];
    let _e293 = c_5;
    let _e295 = (*direction)[2u];
    param_11 = vec3<f32>(((_e278 * _e280) - (_e282 * _e284)), _e288, ((_e289 * _e291) + (_e293 * _e295)));
    let _e299 = (*pitch_2);
    param_12 = _e299;
    let _e300 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e300;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e267 = (*face_1);
    let _e268 = (*layer);
    let _e273 = (*grid);
    let _e275 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e267 + vec2<f32>(0f, (6f + (8f * _e268)))) / _e273), 0f);
    return _e275.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e271 = (*roughness_2);
    row = (_e271 * 5f);
    let _e273 = (*face_2);
    let _e274 = row;
    let _e276 = (*layer_1);
    lo_1 = (_e273 + vec2<f32>(0f, (floor(_e274) + (8f * _e276))));
    let _e281 = (*face_2);
    let _e282 = row;
    let _e284 = (*layer_1);
    hi_1 = (_e281 + vec2<f32>(0f, (ceil(_e282) + (8f * _e284))));
    let _e289 = lo_1;
    let _e290 = (*grid_1);
    let _e292 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e289 / _e290), 0f);
    let _e294 = hi_1;
    let _e295 = (*grid_1);
    let _e297 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e294 / _e295), 0f);
    let _e299 = row;
    return mix(_e292.xyz, _e297.xyz, vec3(fract(_e299)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e274 = (*i_1);
    let _e279 = unnamed.reflectionData[(4i + (2i * _e274))];
    center = _e279.xyz;
    let _e281 = (*i_1);
    let _e286 = unnamed.reflectionData[(5i + (2i * _e281))];
    extents = _e286.xyz;
    let _e288 = center;
    let _e289 = extents;
    let _e291 = (*p_1);
    low = ((_e288 - _e289) - _e291);
    let _e293 = center;
    let _e294 = extents;
    let _e296 = (*p_1);
    high = ((_e293 + _e294) - _e296);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e298 = axis;
        if (_e298 < 3i) {
            let _e300 = axis;
            let _e302 = (*r)[_e300];
            if (abs(_e302) >= 0.000001f) {
                let _e305 = t;
                let _e306 = axis;
                let _e308 = low[_e306];
                let _e309 = axis;
                let _e311 = (*r)[_e309];
                let _e313 = axis;
                let _e315 = high[_e313];
                let _e316 = axis;
                let _e318 = (*r)[_e316];
                t = min(_e305, max((_e308 / _e311), (_e315 / _e318)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e322 = axis;
            axis = (_e322 + 1i);
        }
    }
    let _e324 = t;
    if (_e324 < 100000000000000000000000000000f) {
        let _e326 = (*p_1);
        let _e327 = (*r);
        let _e328 = t;
        let _e332 = center;
        local_6 = ((_e326 + (_e327 * max(_e328, 0f))) - _e332);
    } else {
        let _e334 = (*r);
        local_6 = _e334;
    }
    let _e335 = local_6;
    return _e335;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e271 = (*i_2);
    let _e276 = unnamed.reflectionData[(4i + (2i * _e271))];
    shape = _e276;
    let _e277 = (*i_2);
    let _e282 = unnamed.reflectionData[(5i + (2i * _e277))];
    size_1 = _e282;
    let _e283 = size_1;
    let _e285 = (*p_2);
    let _e286 = shape;
    inside_1 = (_e283.xyz - abs((_e285 - _e286.xyz)));
    let _e292 = inside_1[0u];
    let _e294 = inside_1[1u];
    let _e296 = inside_1[2u];
    margin = min(_e292, min(_e294, _e296));
    let _e299 = margin;
    if (_e299 <= 0f) {
        return 0f;
    }
    let _e302 = shape[3u];
    if (_e302 > 0f) {
        let _e304 = margin;
        let _e306 = shape[3u];
        local_7 = min((_e304 / _e306), 1f);
    } else {
        local_7 = 1f;
    }
    let _e309 = local_7;
    return _e309;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_3623_: bool;

    phi_3623_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e268 = unnamed.reflectionData[3i][0u];
        phi_3623_ = (_e268 < 0.5f);
    }
    let _e271 = phi_3623_;
    if _e271 {
        return 1f;
    }
    let _e272 = gl_FragCoord_1;
    let _e275 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e272.xy), 0i);
    return _e275.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e266 = (*ndc_1);
    uv_3 = ((_e266.xy * 0.5f) + vec2(0.5f));
    let _e272 = uv_3[1u];
    uv_3[1u] = (1f - _e272);
    let _e275 = uv_3;
    return _e275;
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
    var phi_3031_: bool;
    var phi_3038_: bool;
    var phi_3046_: bool;
    var phi_3053_: bool;
    var phi_3157_: bool;
    var phi_3178_: bool;

    let _e319 = unnamed.reflectionData[0i];
    settings = _e319;
    let _e322 = unnamed.reflectionData[1i];
    history = _e322;
    phi_3031_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e327 = unnamed.reflectionData[3i][1u];
        phi_3031_ = (_e327 < 0.5f);
    }
    let _e330 = phi_3031_;
    phi_3038_ = _e330;
    if !(_e330) {
        let _e333 = history[2u];
        phi_3038_ = (_e333 < 0.5f);
    }
    let _e336 = phi_3038_;
    phi_3046_ = _e336;
    if !(_e336) {
        let _e338 = (*roughness_3);
        let _e340 = history[0u];
        phi_3046_ = (_e338 >= _e340);
    }
    let _e343 = phi_3046_;
    phi_3053_ = _e343;
    if !(_e343) {
        let _e346 = settings[0u];
        phi_3053_ = (_e346 <= 0f);
    }
    let _e349 = phi_3053_;
    if _e349 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e350 = (*v_1);
    let _e352 = (*n_3);
    r_1 = reflect(-(_e350), _e352);
    let _e355 = settings[1u];
    reach_1 = _e355;
    let _e357 = settings[3u];
    thickness = _e357;
    let _e359 = settings[2u];
    steps = i32(_e359);
    let _e361 = camera_1;
    let _e363 = world_1;
    eyeDistance = distance(_e361.xyz, _e363);
    let _e365 = world_1;
    let _e366 = (*n_3);
    let _e367 = eyeDistance;
    start = (_e365 + (_e366 * max(0.01f, (0.002f * _e367))));
    last = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e372 = k;
        if (_e372 <= 64i) {
            let _e374 = k;
            let _e375 = steps;
            if (_e374 > _e375) {
                break;
            }
            let _e377 = k;
            let _e379 = steps;
            f = (f32(_e377) / f32(_e379));
            let _e382 = reach_1;
            let _e383 = f;
            let _e385 = f;
            t_1 = ((_e382 * _e383) * _e385);
            let _e387 = start;
            let _e388 = r_1;
            let _e389 = t_1;
            q_1 = (_e387 + (_e388 * _e389));
            let _e394 = unnamed.reflectionMatrices[0i];
            let _e395 = q_1;
            clip = (_e394 * vec4<f32>(_e395.x, _e395.y, _e395.z, 1f));
            let _e402 = clip[3u];
            if (_e402 <= 0f) {
                break;
            }
            let _e404 = clip;
            let _e407 = clip[3u];
            ndc_2 = (_e404.xyz / vec3(_e407));
            let _e410 = ndc_2;
            let _e414 = any((abs(_e410.xy) > vec2<f32>(1f, 1f)));
            phi_3157_ = _e414;
            if !(_e414) {
                let _e417 = ndc_2[2u];
                phi_3157_ = (_e417 > 1f);
            }
            let _e420 = phi_3157_;
            if _e420 {
                break;
            }
            let _e421 = ndc_2;
            param_13 = _e421;
            let _e422 = historyUV_u0028_vf3_u003b((&param_13));
            let _e423 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e422, 0f);
            d_2 = _e423.x;
            let _e425 = d_2;
            let _e426 = (_e425 < 0.9999998f);
            phi_3178_ = _e426;
            if _e426 {
                let _e427 = d_2;
                let _e429 = ndc_2[2u];
                phi_3178_ = (_e427 < _e429);
            }
            let _e432 = phi_3178_;
            if _e432 {
                let _e435 = unnamed.reflectionMatrices[1i];
                let _e436 = ndc_2;
                let _e437 = _e436.xy;
                let _e438 = d_2;
                h_1 = (_e435 * vec4<f32>(_e437.x, _e437.y, _e438, 1f));
                let _e443 = camera_1;
                let _e445 = q_1;
                let _e447 = camera_1;
                let _e449 = h_1;
                let _e452 = h_1[3u];
                gap_1 = (distance(_e443.xyz, _e445) - distance(_e447.xyz, (_e449.xyz / vec3(_e452))));
                let _e457 = gap_1;
                let _e458 = thickness;
                let _e459 = t_1;
                let _e460 = last;
                if (_e457 < (_e458 + (_e459 - _e460))) {
                    let _e464 = t_1;
                    found = _e464;
                    break;
                }
            }
            let _e465 = t_1;
            last = _e465;
            continue;
        } else {
            break;
        }
        continuing {
            let _e466 = k;
            k = (_e466 + 1i);
        }
    }
    let _e468 = found;
    if (_e468 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e470 = last;
    lo_2 = _e470;
    let _e471 = found;
    hi_2 = _e471;
    k_1 = 0i;
    loop {
        let _e472 = k_1;
        if (_e472 < 6i) {
            let _e474 = lo_2;
            let _e475 = hi_2;
            mid = (0.5f * (_e474 + _e475));
            let _e480 = unnamed.reflectionMatrices[0i];
            let _e481 = start;
            let _e482 = r_1;
            let _e483 = mid;
            let _e485 = (_e481 + (_e482 * _e483));
            clip_1 = (_e480 * vec4<f32>(_e485.x, _e485.y, _e485.z, 1f));
            let _e491 = clip_1;
            let _e494 = clip_1[3u];
            ndc_3 = (_e491.xyz / vec3(_e494));
            let _e497 = ndc_3;
            param_14 = _e497;
            let _e498 = historyUV_u0028_vf3_u003b((&param_14));
            let _e499 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e498, 0f);
            d_3 = _e499.x;
            let _e501 = d_3;
            let _e503 = ndc_3[2u];
            if (_e501 < _e503) {
                let _e505 = mid;
                hi_2 = _e505;
            } else {
                let _e506 = mid;
                lo_2 = _e506;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e507 = k_1;
            k_1 = (_e507 + 1i);
        }
    }
    let _e511 = unnamed.reflectionMatrices[0i];
    let _e512 = start;
    let _e513 = r_1;
    let _e514 = hi_2;
    let _e516 = (_e512 + (_e513 * _e514));
    clip_2 = (_e511 * vec4<f32>(_e516.x, _e516.y, _e516.z, 1f));
    let _e522 = clip_2;
    let _e525 = clip_2[3u];
    ndc_4 = (_e522.xyz / vec3(_e525));
    let _e528 = ndc_4;
    param_15 = _e528;
    let _e529 = historyUV_u0028_vf3_u003b((&param_15));
    uv_4 = _e529;
    let _e530 = uv_4;
    let _e531 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e530, 0f);
    d_4 = _e531.x;
    let _e533 = d_4;
    if (_e533 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e537 = unnamed.reflectionMatrices[1i];
    let _e538 = ndc_4;
    let _e539 = _e538.xy;
    let _e540 = d_4;
    h_2 = (_e537 * vec4<f32>(_e539.x, _e539.y, _e540, 1f));
    let _e545 = h_2;
    let _e548 = h_2[3u];
    hit_1 = (_e545.xyz / vec3(_e548));
    let _e553 = unnamed.reflectionMatrices[2i];
    let _e554 = hit_1;
    before = (_e553 * vec4<f32>(_e554.x, _e554.y, _e554.z, 1f));
    let _e561 = before[3u];
    if (_e561 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e563 = before;
    let _e566 = before[3u];
    previous = (_e563.xyz / vec3(_e566));
    let _e569 = previous;
    if any((abs(_e569.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e574 = previous;
    param_16 = _e574;
    let _e575 = historyUV_u0028_vf3_u003b((&param_16));
    back = _e575;
    let _e576 = back;
    let _e577 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e576, 0f);
    pd = _e577.x;
    let _e579 = pd;
    if (_e579 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e583 = unnamed.reflectionMatrices[3i];
    let _e584 = previous;
    let _e585 = _e584.xy;
    let _e586 = pd;
    ph = (_e583 * vec4<f32>(_e585.x, _e585.y, _e586, 1f));
    let _e591 = thickness;
    let _e593 = camera_1;
    let _e595 = hit_1;
    tolerance = max((0.5f * _e591), (0.02f * distance(_e593.xyz, _e595)));
    let _e599 = ph;
    let _e602 = ph[3u];
    let _e605 = hit_1;
    let _e607 = tolerance;
    if (distance((_e599.xyz / vec3(_e602)), _e605) > _e607) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e609 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e609));
    let _e612 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e612));
    let _e617 = back;
    let _e618 = size_2;
    let _e621 = limit_1;
    let _e623 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e617, (vec2(0.5f) / _e618), _e621), 0f);
    c_6 = _e623.xyz;
    let _e625 = (*roughness_3);
    let _e626 = (*roughness_3);
    let _e628 = hi_2;
    let _e630 = camera_1;
    let _e632 = hit_1;
    spread = min((((_e625 * _e626) * _e628) / max(distance(_e630.xyz, _e632), 0.1f)), 0.05f);
    let _e637 = spread;
    let _e639 = size_2[1u];
    if ((_e637 * _e639) >= 1f) {
        let _e642 = spread;
        let _e644 = size_2[1u];
        let _e647 = size_2[0u];
        let _e649 = spread;
        o = vec2<f32>(((_e642 * _e644) / _e647), _e649);
        let _e651 = back;
        let _e652 = o;
        let _e654 = size_2;
        let _e657 = limit_1;
        let _e659 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e651 + _e652), (vec2(0.5f) / _e654), _e657), 0f);
        let _e661 = c_6;
        c_6 = (_e661 + _e659.xyz);
        let _e663 = back;
        let _e664 = o;
        let _e666 = size_2;
        let _e669 = limit_1;
        let _e671 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e663 - _e664), (vec2(0.5f) / _e666), _e669), 0f);
        let _e673 = c_6;
        c_6 = (_e673 + _e671.xyz);
        let _e675 = back;
        let _e677 = o[0u];
        let _e679 = o[1u];
        let _e683 = size_2;
        let _e686 = limit_1;
        let _e688 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e675 + vec2<f32>(_e677, -(_e679))), (vec2(0.5f) / _e683), _e686), 0f);
        let _e690 = c_6;
        c_6 = (_e690 + _e688.xyz);
        let _e692 = back;
        let _e694 = o[0u];
        let _e697 = o[1u];
        let _e700 = size_2;
        let _e703 = limit_1;
        let _e705 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e692 + vec2<f32>(-(_e694), _e697)), (vec2(0.5f) / _e700), _e703), 0f);
        let _e707 = c_6;
        c_6 = (_e707 + _e705.xyz);
        let _e709 = c_6;
        c_6 = (_e709 * 0.2f);
    }
    let _e712 = surfaceMode_1[1u];
    if (_e712 < 0.5f) {
        let _e714 = c_6;
        param_17 = _e714;
        let _e715 = srgbToLinear_u0028_vf3_u003b((&param_17));
        c_6 = _e715;
    }
    let _e717 = sun_1[3u];
    let _e719 = c_6;
    c_6 = (_e719 / vec3(max(_e717, 0.000001f)));
    let _e722 = uv_4;
    let _e723 = uv_4;
    let _e727 = back;
    let _e728 = back;
    edge_1 = min(min(_e722, (vec2(1f) - _e723)), min(_e727, (vec2(1f) - _e728)));
    let _e734 = edge_1[0u];
    let _e736 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e734, _e736));
    let _e739 = hi_2;
    let _e740 = reach_1;
    let _e744 = confidence;
    confidence = (_e744 * (1f - smoothstep(0.75f, 1f, (_e739 / _e740))));
    let _e747 = history[0u];
    let _e750 = history[0u];
    let _e751 = (*roughness_3);
    let _e754 = confidence;
    confidence = (_e754 * (1f - smoothstep((0.7f * _e747), _e750, _e751)));
    let _e756 = r_1;
    let _e757 = (*v_1);
    let _e761 = confidence;
    confidence = (_e761 * (1f - smoothstep(0.55f, 0.9f, dot(_e756, _e757))));
    let _e763 = c_6;
    let _e764 = max(_e763, vec3<f32>(0f, 0f, 0f));
    let _e765 = confidence;
    let _e767 = settings[0u];
    return vec4<f32>(_e764.x, _e764.y, _e764.z, (_e765 * _e767));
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

    let _e330 = unnamed.localLights[0i][1u];
    intensity = _e330;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e331 = (*n_4);
    param_18 = _e331;
    let _e332 = (*v_2);
    param_19 = _e332;
    let _e333 = (*roughness_4);
    param_20 = _e333;
    let _e334 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_18), (&param_19), (&param_20));
    traced = _e334;
    let _e335 = screenOcclusion_u0028_();
    let _e336 = (*ao_1);
    (*ao_1) = (_e336 * _e335);
    let _e338 = intensity;
    if (_e338 < 0f) {
        let _e340 = (*base_2);
        let _e342 = (*metallic_1);
        ambient = ((_e340 * 0.12f) * (1f - _e342));
        let _e346 = traced[3u];
        if (_e346 > 0f) {
            let _e348 = (*n_4);
            let _e349 = (*v_2);
            nv = clamp(dot(_e348, _e349), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e352 = (*roughness_4);
            let _e353 = c0_;
            let _e355 = c1_;
            q_2 = ((_e353 * _e352) + _e355);
            let _e358 = q_2[0u];
            let _e360 = q_2[0u];
            let _e362 = nv;
            let _e367 = q_2[0u];
            let _e370 = q_2[1u];
            a004_ = ((min((_e358 * _e360), exp2((-9.28f * _e362))) * _e367) + _e370);
            let _e372 = a004_;
            let _e374 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e372) + _e374.zw);
            let _e377 = traced;
            let _e380 = traced[3u];
            let _e382 = (*base_2);
            let _e383 = (*metallic_1);
            let _e387 = ab[0u];
            let _e390 = ab[1u];
            let _e394 = (*ao_1);
            (*reflection_1) = (((_e377.xyz * _e380) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e382, vec3(_e383)) * _e387) + vec3(_e390))) * _e394);
        }
        let _e396 = ambient;
        let _e397 = (*ao_1);
        let _e399 = (*reflection_1);
        return ((_e396 * _e397) + _e399);
    }
    let _e404 = unnamed.reflectionData[2i][1u];
    layers = max(_e404, 1f);
    let _e406 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e406));
    let _e409 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e409).x) / 6f);
    let _e414 = (*v_2);
    let _e416 = (*n_4);
    r_2 = reflect(-(_e414), _e416);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e421 = unnamed.reflectionData[2i][0u];
    probes = i32(_e421);
    if NO_PROBES {
        probes = 0i;
    }
    i_3 = 0i;
    loop {
        let _e423 = i_3;
        if (_e423 < 4i) {
            let _e425 = i_3;
            let _e426 = probes;
            let _e428 = rest;
            if ((_e425 >= _e426) || (_e428 <= 0f)) {
                break;
            }
            let _e431 = i_3;
            param_21 = _e431;
            let _e432 = world_1;
            param_22 = _e432;
            let _e433 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_21), (&param_22));
            let _e434 = rest;
            w = min(_e433, _e434);
            let _e436 = w;
            if (_e436 <= 0f) {
                continue;
            }
            let _e438 = w;
            let _e439 = i_3;
            let _e445 = unnamed.reflectionData[(5i + (2i * _e439))][3u];
            scale = (_e438 * _e445);
            let _e447 = scale;
            let _e448 = i_3;
            param_23 = _e448;
            let _e449 = world_1;
            param_24 = _e449;
            let _e450 = r_2;
            param_25 = _e450;
            let _e451 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_23), (&param_24), (&param_25));
            param_26 = _e451;
            let _e452 = pitch_3;
            param_27 = _e452;
            let _e453 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_26), (&param_27));
            let _e454 = i_3;
            param_28 = _e453;
            param_29 = f32((_e454 + 1i));
            let _e457 = (*roughness_4);
            param_30 = _e457;
            let _e458 = grid_2;
            param_31 = _e458;
            let _e459 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_28), (&param_29), (&param_30), (&param_31));
            let _e461 = prefiltered;
            prefiltered = (_e461 + (_e459 * _e447));
            let _e463 = scale;
            let _e464 = (*n_4);
            param_32 = _e464;
            let _e465 = pitch_3;
            param_33 = _e465;
            let _e466 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_32), (&param_33));
            let _e467 = i_3;
            param_34 = _e466;
            param_35 = f32((_e467 + 1i));
            let _e470 = grid_2;
            param_36 = _e470;
            let _e471 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_34), (&param_35), (&param_36));
            let _e473 = irradianceOverPi;
            irradianceOverPi = (_e473 + (_e471 * _e463));
            let _e475 = w;
            let _e476 = rest;
            rest = (_e476 - _e475);
            continue;
        } else {
            break;
        }
        continuing {
            let _e478 = i_3;
            i_3 = (_e478 + 1i);
        }
    }
    let _e480 = rest;
    if (_e480 > 0f) {
        let _e482 = rest;
        let _e483 = intensity;
        let _e485 = r_2;
        param_37 = _e485;
        let _e486 = pitch_3;
        param_38 = _e486;
        let _e487 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_37), (&param_38));
        param_39 = _e487;
        param_40 = 0f;
        let _e488 = (*roughness_4);
        param_41 = _e488;
        let _e489 = grid_2;
        param_42 = _e489;
        let _e490 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_39), (&param_40), (&param_41), (&param_42));
        let _e492 = prefiltered;
        prefiltered = (_e492 + (_e490 * (_e482 * _e483)));
        let _e494 = rest;
        let _e495 = intensity;
        let _e497 = (*n_4);
        param_43 = _e497;
        let _e498 = pitch_3;
        param_44 = _e498;
        let _e499 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_43), (&param_44));
        param_45 = _e499;
        param_46 = 0f;
        let _e500 = grid_2;
        param_47 = _e500;
        let _e501 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_45), (&param_46), (&param_47));
        let _e503 = irradianceOverPi;
        irradianceOverPi = (_e503 + (_e501 * (_e494 * _e495)));
    }
    let _e505 = prefiltered;
    let _e506 = traced;
    let _e509 = traced[3u];
    prefiltered = mix(_e505, _e506.xyz, vec3(_e509));
    let _e512 = (*n_4);
    let _e513 = (*v_2);
    let _e516 = (*roughness_4);
    param_48 = vec2<f32>(clamp(dot(_e512, _e513), 0f, 1f), _e516);
    let _e518 = pitch_3;
    param_49 = _e518;
    let _e519 = innerTile_u0028_vf2_u003b_f1_u003b((&param_48), (&param_49));
    lut = _e519;
    let _e520 = lut;
    let _e522 = grid_2;
    let _e524 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e520 + vec2<f32>(0f, 7f)) / _e522), 0f);
    ab_1 = _e524.xy;
    let _e526 = (*base_2);
    let _e527 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e526, vec3(_e527));
    let _e530 = f0_;
    let _e532 = ab_1[0u];
    let _e535 = ab_1[1u];
    f_1 = ((_e530 * _e532) + vec3(_e535));
    let _e538 = (*ao_1);
    let _e539 = prefiltered;
    let _e541 = f_1;
    (*reflection_1) = ((_e539 * _e538) * _e541);
    let _e543 = (*reflection_1);
    let _e544 = (*ao_1);
    let _e545 = irradianceOverPi;
    let _e547 = (*base_2);
    let _e549 = (*metallic_1);
    let _e552 = f_1;
    return (_e543 + ((((_e545 * _e544) * _e547) * (1f - _e549)) * (vec3(1f) - _e552)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e268 = (*v_3);
    let _e269 = (*v_3);
    length2_ = dot(_e268, _e269);
    let _e271 = length2_;
    if (_e271 > 0.00000000000000000001f) {
        let _e273 = (*v_3);
        let _e274 = length2_;
        local_8 = (_e273 * inverseSqrt(_e274));
    } else {
        let _e277 = (*fallback);
        local_8 = _e277;
    }
    let _e278 = local_8;
    return _e278;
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
    var phi_2134_: bool;
    var phi_2145_: bool;

    let _e295 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e295));
    let _e298 = size_3;
    tile = (_e298 / vec2<f32>(6f, 4f));
    let _e300 = (*distanceToLight);
    let _e303 = tile[0u];
    footprint = ((2f * _e300) / _e303);
    let _e305 = (*spot);
    if _e305 {
        let _e306 = (*outerCos);
        let _e307 = (*outerCos);
        let _e312 = (*outerCos);
        let _e316 = footprint;
        footprint = (_e316 * min(1f, (sqrt(max(0f, (1f - (_e306 * _e307)))) / max(0.001f, _e312))));
    }
    let _e318 = surfaceNormal_1;
    param_50 = _e318;
    param_51 = vec3<f32>(0f, 1f, 0f);
    let _e319 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_50), (&param_51));
    normal = _e319;
    let _e320 = normal;
    let _e321 = (*l);
    nl = dot(_e320, _e321);
    let _e323 = nl;
    if (_e323 < 0f) {
        let _e325 = normal;
        normal = -(_e325);
    }
    let _e327 = world_1;
    let _e328 = footprint;
    let _e329 = normal;
    let _e330 = nl;
    let _e331 = nl;
    let _e337 = (*l);
    receiver = (_e327 + (((_e329 * sqrt(max(0f, (1f - (_e330 * _e331))))) + (_e337 * 0.125f)) * _e328));
    let _e342 = (*spot);
    if _e342 {
        local_9 = 0i;
    } else {
        let _e343 = receiver;
        let _e344 = (*position);
        param_52 = (_e343 - _e344);
        let _e346 = pointFace_u0028_vf3_u003b((&param_52));
        local_9 = _e346;
    }
    let _e347 = local_9;
    face_3 = _e347;
    let _e348 = (*slot);
    let _e350 = face_3;
    let _e354 = unnamed.localMatrices[((6i * _e348) + _e350)];
    let _e355 = receiver;
    clip_3 = (_e354 * vec4<f32>(_e355.x, _e355.y, _e355.z, 1f));
    let _e362 = clip_3[3u];
    if (_e362 <= 0f) {
        return 1f;
    }
    let _e364 = clip_3;
    let _e367 = clip_3[3u];
    p_3 = (_e364.xyz / vec3(_e367));
    let _e371 = p_3[2u];
    let _e372 = (_e371 < 0f);
    phi_2134_ = _e372;
    if !(_e372) {
        let _e375 = p_3[2u];
        phi_2134_ = (_e375 > 1f);
    }
    let _e378 = phi_2134_;
    phi_2145_ = _e378;
    if !(_e378) {
        let _e380 = p_3;
        phi_2145_ = any((abs(_e380.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e386 = phi_2145_;
    if _e386 {
        return 1f;
    }
    let _e387 = p_3;
    uv_5 = ((_e387.xy * 0.5f) + vec2(0.5f));
    let _e393 = uv_5[1u];
    uv_5[1u] = (1f - _e393);
    let _e396 = uv_5;
    let _e397 = tile;
    texel = ((_e396 * _e397) - vec2(0.5f));
    let _e401 = texel;
    first = (floor(_e401) + vec2(0.5f));
    let _e405 = tile;
    let _e406 = face_3;
    let _e408 = (*slot);
    origin = (_e405 * vec2<f32>(f32(_e406), f32(_e408)));
    let _e412 = origin;
    let _e413 = first;
    let _e414 = tile;
    let _e419 = size_3;
    lo_3 = ((_e412 + clamp(_e413, vec2<f32>(0.5f, 0.5f), (_e414 - vec2(0.5f)))) / _e419);
    let _e421 = origin;
    let _e422 = first;
    let _e425 = tile;
    let _e430 = size_3;
    hi_3 = ((_e421 + clamp((_e422 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e425 - vec2(0.5f)))) / _e430);
    let _e432 = texel;
    f_2 = fract(_e432);
    let _e435 = p_3[2u];
    z = (_e435 - 0.0000005f);
    let _e437 = z;
    let _e438 = lo_3;
    let _e439 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e438, 0f);
    a_1 = step(_e437, _e439.x);
    let _e442 = z;
    let _e444 = hi_3[0u];
    let _e446 = lo_3[1u];
    let _e448 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e444, _e446), 0f);
    b = step(_e442, _e448.x);
    let _e451 = z;
    let _e453 = lo_3[0u];
    let _e455 = hi_3[1u];
    let _e457 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e453, _e455), 0f);
    c_7 = step(_e451, _e457.x);
    let _e460 = z;
    let _e461 = hi_3;
    let _e462 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e461, 0f);
    d_5 = step(_e460, _e462.x);
    let _e465 = a_1;
    let _e466 = b;
    let _e468 = f_2[0u];
    let _e470 = c_7;
    let _e471 = d_5;
    let _e473 = f_2[0u];
    let _e476 = f_2[1u];
    return mix(mix(_e465, _e466, _e468), mix(_e470, _e471, _e473), _e476);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e265 = (*index);
    let _e267 = (*index);
    let _e271 = textureLoad(localLightDataTexture, vec2<i32>((_e265 & 255i), (_e267 >> u32(8i))), 0i);
    return _e271;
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

    let _e287 = (*v_4);
    let _e288 = (*l_1);
    param_53 = (_e287 + _e288);
    let _e290 = (*n_5);
    param_54 = _e290;
    let _e291 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_53), (&param_54));
    h_3 = _e291;
    let _e292 = (*n_5);
    let _e293 = (*l_1);
    nl_1 = clamp(dot(_e292, _e293), 0f, 1f);
    let _e296 = (*n_5);
    let _e297 = (*v_4);
    nv_1 = clamp(dot(_e296, _e297), 0f, 1f);
    let _e300 = (*n_5);
    let _e301 = h_3;
    nh = clamp(dot(_e300, _e301), 0f, 1f);
    let _e304 = (*v_4);
    let _e305 = h_3;
    vh = clamp(dot(_e304, _e305), 0f, 1f);
    let _e308 = (*roughness_5);
    let _e309 = (*roughness_5);
    alpha = (_e308 * _e309);
    let _e311 = alpha;
    let _e312 = alpha;
    a2_ = (_e311 * _e312);
    let _e314 = nh;
    let _e315 = nh;
    let _e318 = a2_;
    let _e319 = nh;
    let _e321 = nh;
    f_3 = ((1f - (_e314 * _e315)) + ((_e318 * _e319) * _e321));
    let _e324 = a2_;
    let _e325 = f_3;
    let _e327 = f_3;
    distribution = (_e324 / ((3.1415927f * _e325) * _e327));
    let _e330 = nl_1;
    let _e331 = nv_1;
    let _e332 = nv_1;
    let _e334 = a2_;
    let _e337 = a2_;
    let _e341 = nv_1;
    let _e342 = nl_1;
    let _e343 = nl_1;
    let _e345 = a2_;
    let _e348 = a2_;
    smith = ((_e330 * sqrt((((_e331 * _e332) * (1f - _e334)) + _e337))) + (_e341 * sqrt((((_e342 * _e343) * (1f - _e345)) + _e348))));
    let _e353 = smith;
    if (_e353 > 0f) {
        let _e355 = distribution;
        let _e356 = smith;
        local_10 = (_e355 * (0.5f / _e356));
    } else {
        local_10 = 0f;
    }
    let _e359 = local_10;
    specular = _e359;
    let _e360 = vh;
    schlick = pow((1f - _e360), 5f);
    let _e363 = (*base_3);
    let _e366 = specular;
    let _e368 = schlick;
    dielectric = mix((_e363 / vec3(3.1415927f)), vec3(_e366), vec3((0.04f + (0.96f * _e368))));
    let _e373 = (*base_3);
    let _e374 = schlick;
    let _e377 = specular;
    metal = (mix(_e373, vec3<f32>(1f, 1f, 1f), vec3(_e374)) * _e377);
    let _e379 = nl_1;
    let _e381 = dielectric;
    let _e382 = metal;
    let _e383 = (*metallic_2);
    return (mix(_e381, _e382, vec3(_e383)) * (3.1415927f * _e379));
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

    let _e279 = unnamed.cascadeSettings[2u];
    reach_2 = _e279;
    let _e280 = reach_2;
    let _e282 = (NO_CONTACT_SHADOWS || (_e280 <= 0f));
    phi_983_ = _e282;
    if !(_e282) {
        let _e284 = (*n_6);
        let _e285 = (*l_2);
        phi_983_ = (dot(_e284, _e285) <= 0f);
    }
    let _e289 = phi_983_;
    if _e289 {
        return 1f;
    }
    let _e290 = (*p_4);
    let _e291 = (*n_6);
    let _e292 = reach_2;
    start_1 = (_e290 + (_e291 * (0.02f * _e292)));
    k_2 = 1i;
    loop {
        let _e296 = k_2;
        if (_e296 <= 8i) {
            let _e298 = start_1;
            let _e299 = (*l_2);
            let _e300 = reach_2;
            let _e301 = k_2;
            q_3 = (_e298 + (_e299 * ((_e300 * f32(_e301)) / 8f)));
            let _e308 = unnamed.cameraViewProjection;
            let _e309 = q_3;
            clip_4 = (_e308 * vec4<f32>(_e309.x, _e309.y, _e309.z, 1f));
            let _e316 = clip_4[3u];
            if (_e316 <= 0f) {
                break;
            }
            let _e318 = clip_4;
            let _e321 = clip_4[3u];
            ndc_5 = (_e318.xyz / vec3(_e321));
            let _e324 = ndc_5;
            let _e328 = any((abs(_e324.xy) > vec2<f32>(1f, 1f)));
            phi_1048_ = _e328;
            if !(_e328) {
                let _e331 = ndc_5[2u];
                phi_1048_ = (_e331 < 0f);
            }
            let _e334 = phi_1048_;
            phi_1055_ = _e334;
            if !(_e334) {
                let _e337 = ndc_5[2u];
                phi_1055_ = (_e337 > 1f);
            }
            let _e340 = phi_1055_;
            if _e340 {
                break;
            }
            let _e341 = ndc_5;
            uv_6 = ((_e341.xy * 0.5f) + vec2(0.5f));
            let _e347 = uv_6[1u];
            uv_6[1u] = (1f - _e347);
            let _e350 = uv_6;
            let _e351 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e350, 0f);
            d_6 = _e351.x;
            let _e353 = d_6;
            let _e355 = ndc_5[2u];
            if (_e353 >= _e355) {
                continue;
            }
            let _e358 = unnamed.cameraInverse;
            let _e359 = ndc_5;
            let _e360 = _e359.xy;
            let _e361 = d_6;
            hit_2 = (_e358 * vec4<f32>(_e360.x, _e360.y, _e361, 1f));
            let _e367 = hit_2[3u];
            let _e368 = hit_2;
            let _e371 = (_e368.xyz / vec3(_e367));
            hit_2[0u] = _e371.x;
            hit_2[1u] = _e371.y;
            hit_2[2u] = _e371.z;
            let _e378 = camera_1;
            let _e380 = q_3;
            let _e382 = camera_1;
            let _e384 = hit_2;
            gap_2 = (distance(_e378.xyz, _e380) - distance(_e382.xyz, _e384.xyz));
            let _e388 = gap_2;
            let _e389 = reach_2;
            let _e392 = gap_2;
            let _e393 = reach_2;
            if ((_e388 > (0.01f * _e389)) && (_e392 < _e393)) {
                let _e396 = k_2;
                return (f32((_e396 - 1i)) / 8f);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e400 = k_2;
            k_2 = (_e400 + 1i);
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

    let _e293 = (*i_4);
    let _e296 = unnamed.cascadeTexels[_e293];
    texel_1 = _e296;
    let _e299 = unnamed.cascadeView[3u];
    count_1 = _e299;
    let _e300 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e300).y);
    let _e306 = unnamed.cascadeSettings[1u];
    let _e307 = texel_1;
    let _e308 = size_4;
    let _e311 = size_4;
    radius = max((_e306 / (_e307 * _e308)), (1.5f / _e311));
    let _e314 = (*i_4);
    let _e317 = unnamed.cascadeMatrices[_e314];
    m = _e317;
    let _e318 = m;
    let _e319 = (*p_5);
    let _e320 = (*n_7);
    let _e321 = texel_1;
    let _e324 = (_e319 + (_e320 * (1.4f * _e321)));
    c_8 = (_e318 * vec4<f32>(_e324.x, _e324.y, _e324.z, 1f));
    let _e330 = m;
    let _e331 = (*dpdx_);
    ex = (_e330 * vec4<f32>(_e331.x, _e331.y, _e331.z, 0f)).xyz;
    let _e338 = m;
    let _e339 = (*dpdy_);
    ey = (_e338 * vec4<f32>(_e339.x, _e339.y, _e339.z, 0f)).xyz;
    let _e346 = ex;
    ux = (_e346.xy * 0.5f);
    let _e349 = ey;
    uy = (_e349.xy * 0.5f);
    let _e352 = c_8;
    uv_7 = ((_e352.xy * 0.5f) + vec2(0.5f));
    let _e358 = uv_7[1u];
    uv_7[1u] = (1f - _e358);
    let _e362 = ux[1u];
    ux[1u] = -(_e362);
    let _e366 = uy[1u];
    uy[1u] = -(_e366);
    let _e370 = ux[0u];
    let _e372 = uy[1u];
    let _e375 = ux[1u];
    let _e377 = uy[0u];
    det = ((_e370 * _e372) - (_e375 * _e377));
    let _e380 = det;
    if (abs(_e380) > 0.00000000000001f) {
        let _e384 = ex[2u];
        let _e386 = uy[1u];
        let _e389 = ey[2u];
        let _e391 = ux[1u];
        let _e395 = ey[2u];
        let _e397 = ux[0u];
        let _e400 = ex[2u];
        let _e402 = uy[0u];
        let _e406 = det;
        local_11 = (vec2<f32>(((_e384 * _e386) - (_e389 * _e391)), ((_e395 * _e397) - (_e400 * _e402))) / vec2(_e406));
    } else {
        local_11 = vec2<f32>(0f, 0f);
    }
    let _e409 = local_11;
    slope = _e409;
    let _e410 = radius;
    let _e412 = texel_1;
    let _e414 = size_4;
    let _e416 = (*i_4);
    let _e419 = unnamed.cascadeDepths[_e416];
    limit_2 = ((((4f * _e410) * _e412) * _e414) / _e419);
    let _e422 = c_8[2u];
    let _e423 = texel_1;
    let _e425 = (*i_4);
    let _e428 = unnamed.cascadeDepths[_e425];
    let _e431 = slope;
    let _e433 = size_4;
    let _e435 = limit_2;
    z_1 = ((_e422 - ((0.6f * _e423) / _e428)) - min((length(_e431) / _e433), _e435));
    let _e438 = size_4;
    lo_4 = vec2((0.5f / _e438));
    let _e441 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e441);
    v_5 = 0f;
    k_3 = 0i;
    loop {
        let _e443 = k_3;
        if (_e443 < 12i) {
            let _e445 = k_3;
            indexable = array<vec2<f32>, 12>(vec2<f32>(-0.326f, -0.406f), vec2<f32>(-0.84f, -0.074f), vec2<f32>(-0.696f, 0.457f), vec2<f32>(-0.203f, 0.621f), vec2<f32>(0.962f, -0.195f), vec2<f32>(0.473f, -0.48f), vec2<f32>(0.519f, 0.767f), vec2<f32>(0.185f, -0.893f), vec2<f32>(0.507f, 0.064f), vec2<f32>(0.896f, 0.412f), vec2<f32>(-0.322f, -0.933f), vec2<f32>(-0.792f, -0.598f));
            let _e447 = indexable[_e445];
            let _e448 = radius;
            offset = (_e447 * _e448);
            let _e450 = uv_7;
            let _e451 = offset;
            let _e453 = lo_4;
            let _e454 = hi_4;
            q_4 = clamp((_e450 + _e451), _e453, _e454);
            let _e456 = z_1;
            let _e457 = slope;
            let _e458 = offset;
            let _e460 = limit_2;
            let _e462 = limit_2;
            plane = (_e456 + clamp(dot(_e457, _e458), -(_e460), _e462));
            let _e465 = plane;
            let _e466 = (*i_4);
            let _e469 = q_4[0u];
            let _e471 = count_1;
            let _e474 = q_4[1u];
            let _e476 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e466) + _e469) / _e471), _e474), 0f);
            let _e479 = v_5;
            v_5 = (_e479 + step(_e465, _e476.x));
            continue;
        } else {
            break;
        }
        continuing {
            let _e481 = k_3;
            k_3 = (_e481 + 1i);
        }
    }
    let _e483 = v_5;
    return (_e483 / 12f);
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

    let _e288 = (*p_6);
    let _e289 = camera_1;
    let _e293 = unnamed.cascadeView;
    depth = dot((_e288 - _e289.xyz), _e293.xyz);
    let _e298 = unnamed.cascadeView[3u];
    count_2 = i32(_e298);
    let _e302 = unnamed.cascadeSettings[3u];
    previous_1 = _e302;
    i_5 = 0i;
    loop {
        let _e303 = i_5;
        if (_e303 < 4i) {
            let _e305 = i_5;
            let _e306 = count_2;
            if (_e305 >= _e306) {
                break;
            }
            let _e308 = i_5;
            let _e311 = unnamed.cascadeSplits[_e308];
            split = _e311;
            let _e312 = depth;
            let _e313 = split;
            if (_e312 <= _e313) {
                let _e315 = i_5;
                param_55 = _e315;
                let _e316 = (*p_6);
                param_56 = _e316;
                let _e317 = (*n_8);
                param_57 = _e317;
                let _e318 = (*dpdx_1);
                param_58 = _e318;
                let _e319 = (*dpdy_1);
                param_59 = _e319;
                let _e320 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58), (&param_59));
                v_6 = _e320;
                let _e321 = split;
                let _e322 = previous_1;
                let _e326 = unnamed.cascadeSettings[0u];
                band = ((_e321 - _e322) * _e326);
                let _e328 = band;
                if (_e328 > 0f) {
                    let _e330 = split;
                    let _e331 = band;
                    let _e333 = split;
                    let _e334 = depth;
                    local_12 = smoothstep((_e330 - _e331), _e333, _e334);
                } else {
                    local_12 = 0f;
                }
                let _e336 = local_12;
                f_4 = _e336;
                let _e337 = f_4;
                if (_e337 > 0f) {
                    let _e339 = v_6;
                    let _e340 = i_5;
                    let _e342 = count_2;
                    if ((_e340 + 1i) < _e342) {
                        let _e344 = i_5;
                        param_60 = (_e344 + 1i);
                        let _e346 = (*p_6);
                        param_61 = _e346;
                        let _e347 = (*n_8);
                        param_62 = _e347;
                        let _e348 = (*dpdx_1);
                        param_63 = _e348;
                        let _e349 = (*dpdy_1);
                        param_64 = _e349;
                        let _e350 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_60), (&param_61), (&param_62), (&param_63), (&param_64));
                        local_13 = _e350;
                    } else {
                        local_13 = 1f;
                    }
                    let _e351 = local_13;
                    let _e352 = f_4;
                    v_6 = mix(_e339, _e351, _e352);
                }
                let _e354 = v_6;
                return _e354;
            }
            let _e355 = split;
            previous_1 = _e355;
            continue;
        } else {
            break;
        }
        continuing {
            let _e356 = i_5;
            i_5 = (_e356 + 1i);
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

    let _e272 = (*p_7);
    let _e274 = (*p_7);
    edge_2 = min(_e272.xy, (vec2(1f) - _e274.xy));
    let _e280 = edge_2[0u];
    let _e282 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e280, _e282));
    let _e285 = fade;
    let _e286 = (_e285 == 0f);
    phi_458_ = _e286;
    if !(_e286) {
        let _e289 = (*p_7)[2u];
        phi_458_ = (_e289 < 0f);
    }
    let _e292 = phi_458_;
    phi_465_ = _e292;
    if !(_e292) {
        let _e295 = (*p_7)[2u];
        phi_465_ = (_e295 > 1f);
    }
    let _e298 = phi_465_;
    if _e298 {
        return 1f;
    }
    let _e299 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e299)));
    let _e305 = (*p_7)[2u];
    z_2 = (_e305 - 0.00024f);
    let _e307 = z_2;
    let _e308 = (*p_7);
    let _e310 = textureSample(shadowMapTexture, shadowMapSampler, _e308.xy);
    v_7 = step(_e307, _e310.x);
    let _e313 = d_7;
    a_2 = (_e313 * vec2<f32>(0.53f, 1.23f));
    let _e315 = d_7;
    b_1 = (_e315 * vec2<f32>(1.23f, -0.53f));
    let _e317 = z_2;
    let _e318 = (*p_7);
    let _e320 = a_2;
    let _e322 = textureSample(shadowMapTexture, shadowMapSampler, (_e318.xy + _e320));
    let _e325 = z_2;
    let _e326 = (*p_7);
    let _e328 = a_2;
    let _e330 = textureSample(shadowMapTexture, shadowMapSampler, (_e326.xy - _e328));
    let _e334 = v_7;
    v_7 = (_e334 + (step(_e317, _e322.x) + step(_e325, _e330.x)));
    let _e336 = z_2;
    let _e337 = (*p_7);
    let _e339 = b_1;
    let _e341 = textureSample(shadowMapTexture, shadowMapSampler, (_e337.xy + _e339));
    let _e344 = z_2;
    let _e345 = (*p_7);
    let _e347 = b_1;
    let _e349 = textureSample(shadowMapTexture, shadowMapSampler, (_e345.xy - _e347));
    let _e353 = v_7;
    v_7 = (_e353 + (step(_e336, _e341.x) + step(_e344, _e349.x)));
    let _e355 = v_7;
    let _e357 = fade;
    return mix(1f, (_e355 * 0.2f), _e357);
}

fn hash21_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    var a_3: vec3<f32>;

    let _e266 = (*p_8);
    a_3 = fract((_e266.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e270 = a_3;
    let _e271 = a_3;
    let _e276 = a_3;
    a_3 = (_e276 + vec3(dot(_e270, (_e271.yzx + vec3(33.33f)))));
    let _e280 = a_3[0u];
    let _e282 = a_3[1u];
    let _e285 = a_3[2u];
    return fract(((_e280 + _e282) * _e285));
}

fn noise2_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var q_5: vec2<f32>;
    var f_5: vec2<f32>;
    var param_65: vec2<f32>;
    var param_66: vec2<f32>;
    var param_67: vec2<f32>;
    var param_68: vec2<f32>;

    let _e271 = (*p_9);
    q_5 = floor(_e271);
    let _e273 = (*p_9);
    f_5 = fract(_e273);
    let _e275 = f_5;
    let _e276 = f_5;
    let _e278 = f_5;
    f_5 = ((_e275 * _e276) * (vec2(3f) - (_e278 * 2f)));
    let _e283 = q_5;
    param_65 = _e283;
    let _e284 = hash21_u0028_vf2_u003b((&param_65));
    let _e285 = q_5;
    param_66 = (_e285 + vec2<f32>(1f, 0f));
    let _e287 = hash21_u0028_vf2_u003b((&param_66));
    let _e289 = f_5[0u];
    let _e291 = q_5;
    param_67 = (_e291 + vec2<f32>(0f, 1f));
    let _e293 = hash21_u0028_vf2_u003b((&param_67));
    let _e294 = q_5;
    param_68 = (_e294 + vec2<f32>(1f, 1f));
    let _e296 = hash21_u0028_vf2_u003b((&param_68));
    let _e298 = f_5[0u];
    let _e301 = f_5[1u];
    return mix(mix(_e284, _e287, _e289), mix(_e293, _e296, _e298), _e301);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_10: vec2<f32>;
    var n_9: f32;
    var param_69: vec2<f32>;
    var param_70: vec2<f32>;
    var param_71: vec2<f32>;

    let _e273 = (*xz);
    let _e274 = (*motion);
    let _e276 = (*time);
    let _e280 = (*motion)[2u];
    p_10 = ((_e273 - (_e274.xy * _e276)) / vec2(_e280));
    let _e283 = p_10;
    param_69 = _e283;
    let _e284 = noise2_u0028_vf2_u003b((&param_69));
    let _e286 = p_10;
    param_70 = ((_e286 * 2.03f) + vec2(7.1f));
    let _e290 = noise2_u0028_vf2_u003b((&param_70));
    let _e293 = p_10;
    param_71 = ((_e293 * 4.11f) + vec2(2.3f));
    let _e297 = noise2_u0028_vf2_u003b((&param_71));
    n_9 = (((0.5f * _e284) + (0.3f * _e290)) + (0.2f * _e297));
    let _e301 = (*layer_2)[2u];
    let _e305 = (*layer_2)[2u];
    let _e308 = n_9;
    return smoothstep(((1f - _e301) - 0.12f), ((1f - _e305) + 0.12f), _e308);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_72: vec2<f32>;
    var param_73: f32;
    var param_74: vec4<f32>;
    var param_75: vec4<f32>;
    var phi_1281_: bool;
    var phi_1288_: bool;
    var phi_1295_: bool;

    phi_1281_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e277 = (*layer_3)[1u];
        phi_1281_ = (_e277 <= 0f);
    }
    let _e280 = phi_1281_;
    phi_1288_ = _e280;
    if !(_e280) {
        let _e283 = (*motion_1)[3u];
        phi_1288_ = (_e283 <= 0f);
    }
    let _e286 = phi_1288_;
    phi_1295_ = _e286;
    if !(_e286) {
        let _e289 = (*l_3)[1u];
        phi_1295_ = (_e289 <= 0.01f);
    }
    let _e292 = phi_1295_;
    if _e292 {
        return 1f;
    }
    let _e294 = (*layer_3)[0u];
    let _e296 = (*layer_3)[1u];
    let _e300 = (*p_11)[1u];
    let _e303 = (*l_3)[1u];
    t_2 = (((_e294 + (0.5f * _e296)) - _e300) / _e303);
    let _e305 = t_2;
    if (_e305 <= 0f) {
        return 1f;
    }
    let _e307 = (*p_11);
    let _e309 = (*l_3);
    let _e311 = t_2;
    param_72 = (_e307.xz + (_e309.xz * _e311));
    let _e314 = (*time_1);
    param_73 = _e314;
    let _e315 = (*layer_3);
    param_74 = _e315;
    let _e316 = (*motion_1);
    param_75 = _e316;
    let _e317 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_72), (&param_73), (&param_74), (&param_75));
    let _e319 = (*layer_3)[3u];
    let _e322 = (*layer_3)[1u];
    let _e326 = (*l_3)[1u];
    depth_1 = ((((_e317 * _e319) * _e322) * 0.6f) / _e326);
    let _e328 = depth_1;
    let _e332 = (*motion_1)[3u];
    return mix(1f, exp(-(_e328)), _e332);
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
    var phi_1378_: bool;

    let _e284 = sun_1;
    let _e287 = world_1;
    param_76 = _e287;
    param_77 = normalize(_e284.xyz);
    let _e289 = camera_1[3u];
    param_78 = _e289;
    let _e291 = unnamed.cloudLayer;
    param_79 = _e291;
    let _e293 = unnamed.cloudMotion;
    param_80 = _e293;
    let _e294 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_76), (&param_77), (&param_78), (&param_79), (&param_80));
    clouds = _e294;
    phi_1378_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e298 = unnamed.cascadeView[3u];
        phi_1378_ = (_e298 < 0.5f);
    }
    let _e301 = phi_1378_;
    if _e301 {
        let _e302 = shadowCoord_1;
        param_81 = _e302;
        let _e303 = visibility_u0028_vf3_u003b((&param_81));
        let _e304 = clouds;
        return (_e303 * _e304);
    }
    let _e306 = sun_1;
    l_4 = normalize(_e306.xyz);
    let _e309 = (*n_10);
    let _e310 = l_4;
    if (dot(_e309, _e310) < 0f) {
        let _e313 = (*n_10);
        local_14 = -(_e313);
    } else {
        let _e315 = (*n_10);
        local_14 = _e315;
    }
    let _e316 = local_14;
    b_2 = _e316;
    let _e317 = world_1;
    param_82 = _e317;
    let _e318 = b_2;
    param_83 = _e318;
    let _e319 = (*dpdx_2);
    param_84 = _e319;
    let _e320 = (*dpdy_2);
    param_85 = _e320;
    let _e321 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85));
    let _e322 = world_1;
    param_86 = _e322;
    let _e323 = b_2;
    param_87 = _e323;
    let _e324 = l_4;
    param_88 = _e324;
    let _e325 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_86), (&param_87), (&param_88));
    let _e327 = clouds;
    return ((_e321 * _e325) * _e327);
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
        let _e280 = layer_4;
        if (_e280 < 2i) {
            let _e282 = (*xz_1);
            let _e284 = layer_4;
            let _e287 = layer_4;
            p_12 = ((_e282 * 3.1f) + vec2<f32>((f32(_e284) * 17.3f), (f32(_e287) * 7.9f)));
            let _e292 = p_12;
            cell = floor(_e292);
            let _e294 = cell;
            let _e295 = layer_4;
            param_89 = (_e294 + vec2((f32(_e295) * 31f)));
            let _e300 = hash21_u0028_vf2_u003b((&param_89));
            seed = _e300;
            let _e301 = cell;
            let _e304 = seed;
            let _e305 = cell;
            param_90 = (_e305 + vec2(5.7f));
            let _e308 = hash21_u0028_vf2_u003b((&param_90));
            center_1 = ((_e301 + vec2(0.25f)) + (vec2<f32>(_e304, _e308) * 0.5f));
            let _e312 = (*time_2);
            let _e314 = seed;
            age = fract(((_e312 * 1.1f) + (_e314 * 7.3f)));
            let _e318 = p_12;
            let _e319 = center_1;
            d_8 = (_e318 - _e319);
            let _e321 = d_8;
            r_3 = length(_e321);
            let _e323 = r_3;
            let _e324 = age;
            ring = (_e323 - (_e324 * 0.45f));
            let _e327 = ring;
            let _e330 = ring;
            let _e332 = ring;
            let _e337 = age;
            wave = ((sin((_e327 * 42f)) * exp(((-(_e330) * _e332) * 160f))) * (1f - _e337));
            let _e340 = r_3;
            if (_e340 > 0.0001f) {
                let _e342 = d_8;
                let _e343 = r_3;
                let _e346 = wave;
                local_15 = ((_e342 / vec2(_e343)) * _e346);
            } else {
                local_15 = vec2<f32>(0f, 0f);
            }
            let _e348 = local_15;
            let _e349 = slope_1;
            slope_1 = (_e349 + _e348);
            continue;
        } else {
            break;
        }
        continuing {
            let _e351 = layer_4;
            layer_4 = (_e351 + 1i);
        }
    }
    let _e353 = slope_1;
    return (_e353 * 0.5f);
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

    let _e290 = world_1;
    param_91 = _e290;
    let _e291 = shelterCover_u0028_vf3_u003b((&param_91));
    cover_1 = _e291;
    let _e295 = unnamed.weatherData[0i][0u];
    let _e299 = unnamed.weatherData[1i][0u];
    let _e300 = cover_1;
    wet = mix(_e295, _e299, _e300);
    let _e305 = unnamed.weatherData[0i][2u];
    let _e309 = unnamed.weatherData[1i][1u];
    let _e310 = cover_1;
    snow = mix(_e305, _e309, _e310);
    let _e315 = unnamed.weatherData[0i][1u];
    let _e316 = cover_1;
    puddles = (_e315 * (1f - _e316));
    let _e322 = unnamed.weatherData[0i][3u];
    let _e323 = cover_1;
    rain = (_e322 * (1f - _e323));
    let _e327 = (*geometric)[1u];
    up = clamp(_e327, 0f, 1f);
    let _e329 = world_1;
    let _e334 = unnamed.weatherData[2i][3u];
    xz_2 = (_e329.xz / vec2(max(_e334, 0.001f)));
    let _e338 = xz_2;
    param_92 = _e338;
    let _e339 = noise2_u0028_vf2_u003b((&param_92));
    let _e341 = xz_2;
    param_93 = ((_e341 * 2.7f) + vec2(3.1f));
    let _e345 = noise2_u0028_vf2_u003b((&param_93));
    let _e348 = xz_2;
    param_94 = ((_e348 * 7.3f) + vec2(1.7f));
    let _e352 = noise2_u0028_vf2_u003b((&param_94));
    pattern = (((0.62f * _e339) + (0.26f * _e345)) + (0.12f * _e352));
    let _e355 = wet;
    if (_e355 > 0f) {
        let _e357 = wet;
        let _e358 = up;
        let _e362 = pattern;
        w_1 = ((_e357 * (0.45f + (0.55f * _e358))) * (0.85f + (0.3f * _e362)));
        let _e366 = w_1;
        w_1 = clamp(_e366, 0f, 1f);
        let _e368 = w_1;
        let _e370 = (*metallic_3);
        let _e374 = (*base_4);
        (*base_4) = (_e374 * (1f - ((0.5f * _e368) * (1f - _e370))));
        let _e376 = (*roughness_6);
        let _e377 = (*roughness_6);
        let _e379 = w_1;
        (*roughness_6) = mix(_e376, min(_e377, 0.12f), _e379);
    }
    let _e381 = puddles;
    let _e383 = up;
    if ((_e381 > 0f) && (_e383 > 0.9f)) {
        let _e386 = puddles;
        let _e389 = puddles;
        let _e392 = pattern;
        let _e395 = up;
        water = (smoothstep(((1f - _e386) - 0.04f), ((1f - _e389) + 0.04f), (1f - _e392)) * smoothstep(0.9f, 0.97f, _e395));
        let _e398 = water;
        let _e400 = (*metallic_3);
        let _e404 = (*base_4);
        (*base_4) = (_e404 * (1f - ((0.35f * _e398) * (1f - _e400))));
        let _e406 = (*metallic_3);
        let _e407 = water;
        (*metallic_3) = mix(_e406, 0f, _e407);
        let _e409 = (*roughness_6);
        let _e410 = water;
        (*roughness_6) = mix(_e409, 0.02f, _e410);
        let _e412 = (*ao_2);
        let _e413 = water;
        (*ao_2) = mix(_e412, 1f, _e413);
        let _e415 = rain;
        if (_e415 > 0f) {
            let _e417 = rain;
            let _e418 = world_1;
            param_95 = _e418.xz;
            let _e421 = camera_1[3u];
            param_96 = _e421;
            let _e422 = ripples_u0028_vf2_u003b_f1_u003b((&param_95), (&param_96));
            local_16 = (_e422 * _e417);
        } else {
            local_16 = vec2<f32>(0f, 0f);
        }
        let _e424 = local_16;
        slope_2 = _e424;
        let _e425 = (*n_11);
        let _e427 = slope_2[0u];
        let _e430 = slope_2[1u];
        let _e434 = water;
        (*n_11) = normalize(mix(_e425, normalize(vec3<f32>(-(_e427), 1f, -(_e430))), vec3(_e434)));
    }
    let _e438 = snow;
    if (_e438 > 0f) {
        let _e440 = up;
        let _e442 = snow;
        let _e445 = snow;
        let _e448 = pattern;
        let _e451 = world_1;
        param_97 = (_e451.xz * 9.1f);
        let _e454 = noise2_u0028_vf2_u003b((&param_97));
        lying = (smoothstep(0.35f, 0.8f, _e440) * smoothstep(((1f - _e442) - 0.1f), ((1f - _e445) + 0.1f), ((1f - (0.5f * _e448)) - (0.5f * _e454))));
        let _e459 = (*base_4);
        let _e460 = lying;
        (*base_4) = mix(_e459, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e460));
        let _e463 = (*metallic_3);
        let _e464 = lying;
        (*metallic_3) = mix(_e463, 0f, _e464);
        let _e466 = (*roughness_6);
        let _e467 = lying;
        (*roughness_6) = mix(_e466, 0.7f, _e467);
        let _e469 = (*ao_2);
        let _e470 = lying;
        (*ao_2) = mix(_e469, 1f, _e470);
        let _e472 = (*n_11);
        let _e473 = (*geometric);
        let _e474 = lying;
        (*n_11) = normalize(mix(_e472, _e473, vec3(_e474)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e264 = gl_FrontFacing_1;
    let _e266 = mapRegion_1[3u];
    return (_e264 == ((i32(_e266) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_17: vec2<f32>;

    let _e267 = mapRegion_1[1u];
    let _e269 = (*bit);
    if ((i32(_e267) & _e269) != 0i) {
        let _e272 = coord_1;
        local_17 = _e272.zw;
    } else {
        let _e274 = coord_1;
        local_17 = _e274.xy;
    }
    let _e276 = local_17;
    return _e276;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e266 = mapRegion_1[0u];
    let _e268 = (*bit_1);
    return ((i32(_e266) & _e268) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_98: i32;
    var param_99: i32;
    var flags: i32;
    var mode: i32;
    var phi_330_: bool;
    var phi_344_: bool;

    let _e269 = baseFactor_1;
    let _e270 = albedo_1;
    base_5 = (_e269 * _e270);
    param_98 = 1i;
    let _e272 = hasMap_u0028_i1_u003b((&param_98));
    if _e272 {
        param_99 = 1i;
        let _e273 = mapUV_u0028_i1_u003b((&param_99));
        let _e274 = textureSample(baseMapTexture, baseMapSampler, _e273);
        let _e275 = base_5;
        base_5 = (_e275 * _e274);
    }
    let _e278 = mapRegion_1[3u];
    flags = i32(_e278);
    let _e280 = flags;
    mode = (_e280 & 3i);
    let _e282 = flags;
    let _e284 = ((_e282 & 4i) == 0i);
    phi_330_ = _e284;
    if _e284 {
        let _e285 = backFace_u0028_();
        phi_330_ = _e285;
    }
    let _e287 = phi_330_;
    if _e287 {
        discard;
    }
    let _e288 = mode;
    let _e289 = (_e288 == 1i);
    phi_344_ = _e289;
    if _e289 {
        let _e291 = base_5[3u];
        let _e293 = mapRegion_1[2u];
        phi_344_ = (_e291 < _e293);
    }
    let _e296 = phi_344_;
    if _e296 {
        discard;
    }
    let _e297 = mode;
    if (_e297 != 2i) {
        base_5[3u] = 1f;
    }
    let _e300 = base_5;
    return _e300;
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

    let _e281 = world_1;
    let _e282 = dpdx(_e281);
    dx = _e282;
    let _e283 = world_1;
    let _e284 = dpdy(_e283);
    dy = _e284;
    param_100 = 2i;
    let _e285 = mapUV_u0028_i1_u003b((&param_100));
    normalUV = _e285;
    let _e286 = normalUV;
    let _e287 = dpdx(_e286);
    uvX = _e287;
    let _e288 = normalUV;
    let _e289 = dpdy(_e288);
    uvY = _e289;
    let _e291 = uvX[0u];
    let _e293 = uvY[1u];
    let _e296 = uvX[1u];
    let _e298 = uvY[0u];
    det_1 = ((_e291 * _e293) - (_e296 * _e298));
    let _e301 = det_1;
    let _e302 = det_1;
    let _e304 = uvX;
    let _e305 = uvX;
    let _e308 = uvY;
    let _e309 = uvY;
    if ((_e301 * _e302) <= ((0.0000000001f * dot(_e304, _e305)) * dot(_e308, _e309))) {
        let _e313 = (*n_12);
        return _e313;
    }
    let _e314 = dx;
    let _e316 = uvY[1u];
    let _e318 = dy;
    let _e320 = uvX[1u];
    let _e323 = det_1;
    du = (((_e314 * _e316) - (_e318 * _e320)) * sign(_e323));
    let _e326 = dy;
    let _e328 = uvX[0u];
    let _e330 = dx;
    let _e332 = uvY[0u];
    let _e335 = det_1;
    dv = (((_e326 * _e328) - (_e330 * _e332)) * sign(_e335));
    let _e338 = du;
    let _e339 = (*n_12);
    let _e340 = (*n_12);
    let _e341 = du;
    tangent = (_e338 - (_e339 * dot(_e340, _e341)));
    let _e345 = tangent;
    let _e346 = tangent;
    let _e348 = du;
    let _e349 = du;
    if (dot(_e345, _e346) <= (0.0000000001f * dot(_e348, _e349))) {
        let _e353 = (*n_12);
        return _e353;
    }
    let _e354 = tangent;
    tangent = normalize(_e354);
    let _e356 = (*n_12);
    let _e357 = tangent;
    bitangent = cross(_e356, _e357);
    let _e359 = bitangent;
    let _e360 = dv;
    handedness = dot(_e359, _e360);
    let _e362 = handedness;
    let _e363 = handedness;
    let _e365 = dv;
    let _e366 = dv;
    if ((_e362 * _e363) <= (0.0000000001f * dot(_e365, _e366))) {
        let _e370 = (*n_12);
        return _e370;
    }
    let _e371 = (*sampleRGB);
    local_18 = ((_e371 * 2f) - vec3(1f));
    let _e376 = emissionNormal_1[3u];
    let _e377 = local_18;
    let _e379 = (_e377.xy * _e376);
    local_18[0u] = _e379.x;
    local_18[1u] = _e379.y;
    let _e384 = tangent;
    let _e386 = local_18[0u];
    let _e388 = bitangent;
    let _e389 = handedness;
    let _e393 = local_18[1u];
    let _e396 = (*n_12);
    let _e398 = local_18[2u];
    param_101 = (((_e384 * _e386) + ((_e388 * sign(_e389)) * _e393)) + (_e396 * _e398));
    let _e401 = (*n_12);
    param_102 = _e401;
    let _e402 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_101), (&param_102));
    return _e402;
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
    var phi_4423_: bool;

    let _e398 = emissionNormal_1;
    emission = _e398.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e400 = surfaceNormal_1;
    param_103 = _e400;
    param_104 = vec3<f32>(0f, 1f, 0f);
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_103), (&param_104));
    n_13 = _e401;
    let _e402 = world_1;
    let _e403 = dpdx(_e402);
    dpdx_3 = _e403;
    let _e404 = world_1;
    let _e405 = dpdy(_e404);
    dpdy_3 = _e405;
    param_105 = 2i;
    let _e406 = hasMap_u0028_i1_u003b((&param_105));
    if _e406 {
        param_106 = 2i;
        let _e407 = mapUV_u0028_i1_u003b((&param_106));
        let _e408 = textureSample(normalMapTexture, normalMapSampler, _e407);
        encoded = _e408.xyz;
        let _e411 = mapRegion_1[3u];
        if ((i32(_e411) & 16i) != 0i) {
            let _e415 = encoded;
            xy = ((_e415.xy * 2f) - vec2(1f));
            let _e420 = xy;
            let _e421 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e420, _e421))))));
        }
        let _e429 = n_13;
        param_107 = _e429;
        let _e430 = encoded;
        param_108 = _e430;
        let _e431 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_107), (&param_108));
        n_13 = _e431;
    }
    param_109 = 4i;
    let _e432 = hasMap_u0028_i1_u003b((&param_109));
    if _e432 {
        param_110 = 4i;
        let _e433 = mapUV_u0028_i1_u003b((&param_110));
        let _e434 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e433);
        let _e435 = _e434.yz;
        orm[1u] = _e435.x;
        orm[2u] = _e435.y;
    }
    param_111 = 8i;
    let _e440 = hasMap_u0028_i1_u003b((&param_111));
    if _e440 {
        param_112 = 8i;
        let _e441 = mapUV_u0028_i1_u003b((&param_112));
        let _e442 = textureSample(occlusionMapTexture, occlusionMapSampler, _e441);
        orm[0u] = _e442.x;
    }
    param_113 = 16i;
    let _e445 = hasMap_u0028_i1_u003b((&param_113));
    if _e445 {
        param_114 = 16i;
        let _e446 = mapUV_u0028_i1_u003b((&param_114));
        let _e447 = textureSample(emissiveMapTexture, emissiveMapSampler, _e446);
        let _e449 = emission;
        emission = (_e449 * _e447.xyz);
    }
    let _e451 = mappedBase_u0028_();
    base_6 = _e451;
    let _e452 = backFace_u0028_();
    if _e452 {
        let _e453 = n_13;
        n_13 = -(_e453);
    }
    let _e456 = metalRoughOcclusion_1[0u];
    let _e458 = orm[2u];
    metallic_4 = clamp((_e456 * _e458), 0f, 1f);
    let _e462 = metalRoughOcclusion_1[1u];
    let _e464 = orm[1u];
    roughness_7 = clamp((_e462 * _e464), 0.045f, 1f);
    let _e468 = orm[0u];
    let _e470 = metalRoughOcclusion_1[2u];
    ao_3 = mix(1f, _e468, _e470);
    let _e475 = unnamed.weatherData[1i][3u];
    let _e476 = (_e475 > 0f);
    phi_4423_ = _e476;
    if !(_e476) {
        let _e480 = unnamed.weatherData[0i];
        let _e483 = unnamed.weatherData[0i];
        let _e488 = unnamed.weatherData[1i][0u];
        let _e493 = unnamed.weatherData[1i][1u];
        phi_4423_ = (((dot(_e480, _e483) + _e488) + _e493) > 0f);
    }
    let _e497 = phi_4423_;
    weather = _e497;
    if NO_WEATHER {
        weather = false;
    }
    let _e498 = weather;
    if _e498 {
        let _e499 = base_6;
        b_3 = _e499.xyz;
        let _e501 = surfaceNormal_1;
        param_115 = _e501;
        param_116 = vec3<f32>(0f, 1f, 0f);
        let _e502 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_115), (&param_116));
        let _e503 = b_3;
        param_117 = _e503;
        let _e504 = metallic_4;
        param_118 = _e504;
        let _e505 = roughness_7;
        param_119 = _e505;
        let _e506 = ao_3;
        param_120 = _e506;
        let _e507 = n_13;
        param_121 = _e507;
        param_122 = _e502;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_117), (&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
        let _e508 = param_117;
        b_3 = _e508;
        let _e509 = param_118;
        metallic_4 = _e509;
        let _e510 = param_119;
        roughness_7 = _e510;
        let _e511 = param_120;
        ao_3 = _e511;
        let _e512 = param_121;
        n_13 = _e512;
        let _e513 = b_3;
        base_6[0u] = _e513.x;
        base_6[1u] = _e513.y;
        base_6[2u] = _e513.z;
    }
    let _e523 = unnamed.localLights[2i][3u];
    if (_e523 > 0.5f) {
        let _e526 = metalRoughOcclusion_1[3u];
        let _e528 = metallic_4;
        local_19 = (clamp(_e526, 0f, 1f) * (1f - _e528));
    } else {
        local_19 = 0f;
    }
    let _e531 = local_19;
    transmittedFraction = _e531;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e532 = base_6;
    let _e534 = transmittedFraction;
    shadedBase = (_e532.xyz * (1f - _e534));
    let _e537 = camera_1;
    let _e539 = world_1;
    param_123 = (_e537.xyz - _e539);
    let _e541 = n_13;
    param_124 = _e541;
    let _e542 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_123), (&param_124));
    v_8 = _e542;
    let _e543 = sun_1;
    param_125 = _e543.xyz;
    param_126 = vec3<f32>(0f, 0f, 0f);
    let _e545 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_125), (&param_126));
    l_5 = _e545;
    let _e546 = surfaceNormal_1;
    param_127 = _e546;
    let _e547 = n_13;
    param_128 = _e547;
    let _e548 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_127), (&param_128));
    param_129 = _e548;
    let _e549 = dpdx_3;
    param_130 = _e549;
    let _e550 = dpdy_3;
    param_131 = _e550;
    let _e551 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131));
    shadow_1 = _e551;
    let _e552 = shadedBase;
    param_132 = _e552;
    let _e553 = metallic_4;
    param_133 = _e553;
    let _e554 = roughness_7;
    param_134 = _e554;
    let _e555 = n_13;
    param_135 = _e555;
    let _e556 = v_8;
    param_136 = _e556;
    let _e557 = l_5;
    param_137 = _e557;
    let _e558 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_132), (&param_133), (&param_134), (&param_135), (&param_136), (&param_137));
    let _e559 = shadow_1;
    direct_1 = (_e558 * _e559);
    first_1 = 0i;
    count_3 = 0i;
    let _e564 = unnamed.localLights[0i][0u];
    clustered = (_e564 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e566 = clustered;
    if _e566 {
        let _e569 = unnamed.localLights[1i];
        grid_3 = _e569;
        let _e572 = unnamed.localLights[2i];
        slices = _e572;
        let _e573 = screenPosition_1;
        let _e576 = screenPosition_1[2u];
        ndc_6 = (_e573.xy / vec2(_e576));
        let _e579 = ndc_6;
        let _e583 = grid_3;
        let _e587 = grid_3;
        tile_1 = vec2<i32>(clamp(floor((((_e579 * 0.5f) + vec2(0.5f)) * _e583.xy)), vec2<f32>(0f, 0f), (_e587.xy - vec2(1f))));
        let _e593 = world_1;
        let _e594 = camera_1;
        range = length((_e593 - _e594.xyz));
        let _e598 = range;
        let _e600 = slices[0u];
        if (_e598 <= _e600) {
            local_20 = 0i;
        } else {
            let _e602 = range;
            let _e604 = slices[0u];
            let _e608 = slices[1u];
            local_20 = i32(floor((log((_e602 / _e604)) * _e608)));
        }
        let _e612 = local_20;
        slice = _e612;
        let _e613 = slice;
        let _e615 = grid_3[2u];
        if (_e613 < i32(_e615)) {
            let _e618 = slice;
            let _e620 = grid_3[1u];
            let _e624 = tile_1[1u];
            let _e627 = grid_3[0u];
            let _e631 = tile_1[0u];
            cluster = ((((_e618 * i32(_e620)) + _e624) * i32(_e627)) + _e631);
            let _e634 = grid_3[3u];
            let _e636 = cluster;
            param_138 = (i32(_e634) + (_e636 / 2i));
            let _e639 = lightTexel_u0028_i1_u003b((&param_138));
            ranges = _e639;
            let _e640 = cluster;
            if ((_e640 & 1i) == 0i) {
                let _e643 = ranges;
                local_21 = _e643.xy;
            } else {
                let _e645 = ranges;
                local_21 = _e645.zw;
            }
            let _e647 = local_21;
            entry_1 = _e647;
            let _e649 = entry_1[0u];
            first_1 = i32(_e649);
            let _e652 = entry_1[1u];
            count_3 = i32(_e652);
        }
    }
    k_4 = 0i;
    loop {
        let _e654 = k_4;
        let _e655 = count_3;
        if (_e654 < _e655) {
            let _e657 = first_1;
            let _e658 = k_4;
            item = (_e657 + _e658);
            let _e663 = unnamed.localLights[2i][2u];
            let _e665 = item;
            param_139 = (i32(_e663) + (_e665 / 4i));
            let _e668 = lightTexel_u0028_i1_u003b((&param_139));
            let _e669 = item;
            let _e670 = (_e669 & 3i);
            i_6 = i32(select(select(select(_e668[0i], _e668[1i], (1i == _e670)), _e668[2i], (2i == _e670)), _e668[3i], (3i == _e670)));
            let _e686 = i_6;
            offset_1 = (4i * _e686);
            let _e688 = offset_1;
            param_140 = _e688;
            let _e689 = lightTexel_u0028_i1_u003b((&param_140));
            source = _e689;
            let _e690 = offset_1;
            param_141 = (_e690 + 1i);
            let _e692 = lightTexel_u0028_i1_u003b((&param_141));
            intensity_1 = _e692;
            let _e693 = intensity_1;
            if !(any((_e693.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e698 = source;
            let _e700 = world_1;
            delta = (_e698.xyz - _e700);
            let _e702 = delta;
            let _e703 = delta;
            d2_ = dot(_e702, _e703);
            let _e706 = source[3u];
            let _e708 = source[3u];
            r2_ = (_e706 * _e708);
            let _e710 = d2_;
            let _e712 = d2_;
            let _e713 = r2_;
            if ((_e710 <= 0.00000000000000000001f) || (_e712 >= _e713)) {
                continue;
            }
            let _e716 = delta;
            let _e717 = d2_;
            toward = (_e716 * inverseSqrt(_e717));
            let _e720 = n_13;
            let _e721 = toward;
            if (dot(_e720, _e721) <= 0f) {
                continue;
            }
            let _e724 = d2_;
            let _e725 = r2_;
            ratio = (_e724 / _e725);
            let _e727 = ratio;
            let _e728 = ratio;
            cutoff = max(0f, (1f - (_e727 * _e728)));
            let _e732 = cutoff;
            let _e733 = cutoff;
            let _e735 = d2_;
            attenuation = ((_e732 * _e733) / max(_e735, 0.0001f));
            let _e739 = intensity_1[3u];
            spot_1 = (_e739 > 0.5f);
            let _e741 = offset_1;
            param_142 = (_e741 + 2i);
            let _e743 = lightTexel_u0028_i1_u003b((&param_142));
            cone = _e743;
            let _e744 = offset_1;
            param_143 = (_e744 + 3i);
            let _e746 = lightTexel_u0028_i1_u003b((&param_143));
            settings_1 = _e746;
            let _e747 = spot_1;
            if _e747 {
                let _e748 = cone;
                let _e750 = toward;
                angle = dot(_e748.xyz, -(_e750));
                let _e753 = angle;
                let _e755 = cone[3u];
                if (_e753 <= _e755) {
                    continue;
                }
                let _e758 = settings_1[0u];
                let _e760 = cone[3u];
                if (_e758 > _e760) {
                    let _e763 = cone[3u];
                    let _e765 = settings_1[0u];
                    let _e766 = angle;
                    let _e768 = attenuation;
                    attenuation = (_e768 * smoothstep(_e763, _e765, _e766));
                }
            }
            let _e771 = settings_1[1u];
            if (_e771 > 0.5f) {
                let _e774 = settings_1[1u];
                let _e777 = d2_;
                param_144 = (i32(_e774) - 1i);
                let _e779 = spot_1;
                param_145 = _e779;
                let _e780 = source;
                param_146 = _e780.xyz;
                let _e782 = toward;
                param_147 = _e782;
                param_148 = sqrt(_e777);
                let _e784 = cone[3u];
                param_149 = _e784;
                let _e785 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_144), (&param_145), (&param_146), (&param_147), (&param_148), (&param_149));
                let _e786 = attenuation;
                attenuation = (_e786 * _e785);
            }
            let _e788 = shadedBase;
            param_150 = _e788;
            let _e789 = metallic_4;
            param_151 = _e789;
            let _e790 = roughness_7;
            param_152 = _e790;
            let _e791 = n_13;
            param_153 = _e791;
            let _e792 = v_8;
            param_154 = _e792;
            let _e793 = toward;
            param_155 = _e793;
            let _e794 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_150), (&param_151), (&param_152), (&param_153), (&param_154), (&param_155));
            let _e795 = intensity_1;
            let _e798 = attenuation;
            let _e801 = direct_1;
            direct_1 = (_e801 + ((_e794 * _e795.xyz) * (_e798 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e803 = k_4;
            k_4 = (_e803 + 1i);
        }
    }
    let _e805 = shadedBase;
    param_156 = _e805;
    let _e806 = metallic_4;
    param_157 = _e806;
    let _e807 = roughness_7;
    param_158 = _e807;
    let _e808 = ao_3;
    param_159 = _e808;
    let _e809 = n_13;
    param_160 = _e809;
    let _e810 = v_8;
    param_161 = _e810;
    let _e811 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_156), (&param_157), (&param_158), (&param_159), (&param_160), (&param_161), (&param_162));
    let _e812 = param_162;
    reflection_2 = _e812;
    ambient_1 = _e811;
    let _e813 = shadedBase;
    param_163 = _e813;
    let _e814 = metallic_4;
    param_164 = _e814;
    let _e815 = ao_3;
    param_165 = _e815;
    let _e816 = n_13;
    param_166 = _e816;
    let _e817 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_163), (&param_164), (&param_165), (&param_166));
    flash_1 = _e817;
    let _e818 = debugView_u0028_();
    view_1 = _e818;
    let _e819 = view_1;
    if (_e819 != 0i) {
        let _e821 = direct_1;
        let _e822 = flash_1;
        let _e825 = sun_1[3u];
        let _e827 = ambient_1;
        let _e828 = reflection_2;
        let _e831 = sun_1[3u];
        let _e833 = reflection_2;
        let _e835 = sun_1[3u];
        let _e837 = view_1;
        param_167 = _e837;
        let _e838 = base_6;
        param_168 = _e838.xyz;
        let _e840 = n_13;
        param_169 = _e840;
        let _e841 = roughness_7;
        param_170 = _e841;
        param_171 = ((_e821 + _e822) * _e825);
        param_172 = ((_e827 - _e828) * _e831);
        param_173 = (_e833 * _e835);
        let _e842 = shadow_1;
        param_174 = _e842;
        let _e843 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_167), (&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173), (&param_174));
        return _e843;
    }
    let _e844 = flash_1;
    let _e845 = ambient_1;
    ambient_1 = (_e845 + _e844);
    let _e847 = direct_1;
    let _e848 = ambient_1;
    let _e850 = emission;
    param_175 = ((_e847 + _e848) + _e850);
    let _e852 = applyHaze_u0028_vf3_u003b((&param_175));
    let _e854 = sun_1[3u];
    radiance = (_e852 * _e854);
    let _e856 = transmittedFraction;
    if (_e856 > 0f) {
        let _e858 = n_13;
        let _e859 = v_8;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e858, _e859), 0f, 1f)), 5f)));
        let _e866 = n_13;
        param_176 = _e866;
        let _e867 = v_8;
        param_177 = _e867;
        let _e868 = roughness_7;
        param_178 = _e868;
        let _e869 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_176), (&param_177), (&param_178));
        let _e870 = base_6;
        let _e873 = transmittedFraction;
        let _e874 = fresnelLoss;
        let _e878 = radiance;
        radiance = (_e878 + ((_e869 * _e870.xyz) * (_e873 * (1f - _e874))));
    }
    let _e881 = surfaceMode_1[1u];
    if (_e881 > 0.5f) {
        let _e883 = radiance;
        let _e886 = clamp(_e883, vec3(0f), vec3(65504f));
        let _e888 = base_6[3u];
        return vec4<f32>(_e886.x, _e886.y, _e886.z, _e888);
    }
    let _e893 = radiance;
    param_179 = _e893;
    let _e894 = linearToSrgb_u0028_vf3_u003b((&param_179));
    let _e896 = base_6[3u];
    return vec4<f32>(_e894.x, _e894.y, _e894.z, _e896);
}

fn main_1() {
    let _e264 = physicalColor_u0028_();
    pixel = _e264;
    let _e265 = debugView_u0028_();
    if (_e265 == 0i) {
        let _e267 = softEdge_u0028_();
        let _e269 = pixel[3u];
        pixel[3u] = (_e269 * _e267);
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
