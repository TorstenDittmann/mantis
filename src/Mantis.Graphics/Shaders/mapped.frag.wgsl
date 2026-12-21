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
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceNormal_1: vec3<f32>;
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

    let _e270 = screenPosition[3u];
    reach = _e270;
    let _e271 = reach;
    if (_e271 <= 0f) {
        return 1f;
    }
    let _e273 = screenPosition;
    let _e276 = screenPosition[2u];
    ndc = (_e273.xy / vec2(_e276));
    let _e279 = ndc;
    uv = ((_e279 * 0.5f) + vec2(0.5f));
    let _e284 = uv[1u];
    uv[1u] = (1f - _e284);
    let _e287 = uv;
    let _e288 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e287, 0f);
    d = _e288.x;
    let _e290 = d;
    if (_e290 >= 0.9999998f) {
        return 1f;
    }
    let _e293 = unnamed_1.cameraInverse;
    let _e294 = ndc;
    let _e295 = d;
    hit = (_e293 * vec4<f32>(_e294.x, _e294.y, _e295, 1f));
    let _e301 = hit[3u];
    let _e302 = hit;
    let _e305 = (_e302.xyz / vec3(_e301));
    hit[0u] = _e305.x;
    hit[1u] = _e305.y;
    hit[2u] = _e305.z;
    let _e312 = hit;
    let _e314 = world_1;
    behind = (_e312.xyz - _e314);
    let _e316 = behind;
    let _e317 = world_1;
    let _e319 = unnamed.camera;
    if (dot(_e316, (_e317 - _e319.xyz)) > 0f) {
        let _e324 = behind;
        local = length(_e324);
    } else {
        local = 0f;
    }
    let _e326 = local;
    gap = _e326;
    let _e327 = reach;
    let _e328 = gap;
    return smoothstep(0f, _e327, _e328);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e262 = mapRegion_1[3u];
    return ((i32(_e262) >> u32(6i)) & 15i);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e262 = (*c);
    (*c) = clamp(_e262, vec3(0f), vec3(1f));
    let _e266 = (*c);
    let _e271 = (*c);
    let _e273 = (*c);
    return select(((pow(_e266, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e271 * 12.92f), (_e273 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e262 = (*c_1);
    let _e268 = (*c_1);
    let _e271 = (*c_1);
    return select(pow(((_e262 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e268 / vec3(12.92f)), (_e271 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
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
    var phi_4743_: bool;

    let _e276 = textureDimensions(refractionColorTexture, 0i);
    size = vec2<f32>(vec2<i32>(_e276));
    let _e279 = gl_FragCoord_1;
    let _e281 = size;
    uv_1 = (_e279.xy / _e281);
    let _e284 = surfaceMode[3u];
    if (_e284 > 0f) {
        let _e286 = (*v);
        let _e288 = (*n);
        let _e290 = surfaceMode[2u];
        ray = refract(-(_e286), _e288, (1f / max(_e290, 1f)));
        let _e295 = unnamed_1.cameraViewProjection;
        let _e296 = world_1;
        entry = (_e295 * vec4<f32>(_e296.x, _e296.y, _e296.z, 1f));
        let _e303 = unnamed_1.cameraViewProjection;
        let _e304 = world_1;
        let _e305 = ray;
        let _e307 = surfaceMode[3u];
        let _e309 = (_e304 + (_e305 * _e307));
        exitClip = (_e303 * vec4<f32>(_e309.x, _e309.y, _e309.z, 1f));
        let _e316 = entry[3u];
        let _e317 = (_e316 > 0f);
        phi_4743_ = _e317;
        if _e317 {
            let _e319 = exitClip[3u];
            phi_4743_ = (_e319 > 0f);
        }
        let _e322 = phi_4743_;
        if _e322 {
            let _e323 = exitClip;
            let _e326 = exitClip[3u];
            let _e329 = entry;
            let _e332 = entry[3u];
            screenShift = (((_e323.xy / vec2(_e326)) - (_e329.xy / vec2(_e332))) * 0.5f);
            let _e338 = screenShift[1u];
            screenShift[1u] = -(_e338);
            let _e341 = screenShift;
            let _e342 = uv_1;
            uv_1 = (_e342 + _e341);
        }
    }
    let _e344 = size;
    limit = (vec2(1f) - (vec2(0.5f) / _e344));
    let _e349 = uv_1;
    let _e350 = size;
    let _e353 = limit;
    let _e355 = textureSample(refractionColorTexture, refractionColorSampler, clamp(_e349, (vec2(0.5f) / _e350), _e353));
    c_2 = _e355.xyz;
    let _e357 = (*roughness);
    let _e358 = (*roughness);
    let _e362 = size[1u];
    blurTexels = (((_e357 * _e358) * 0.02f) * _e362);
    let _e364 = blurTexels;
    if (_e364 >= 1f) {
        let _e366 = blurTexels;
        let _e367 = size;
        step_ = (vec2(_e366) / _e367);
        let _e370 = uv_1;
        let _e372 = step_[0u];
        let _e374 = step_[1u];
        let _e377 = size;
        let _e380 = limit;
        let _e382 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e370 + vec2<f32>(_e372, _e374)), (vec2(0.5f) / _e377), _e380));
        let _e384 = c_2;
        c_2 = (_e384 + _e382.xyz);
        let _e386 = uv_1;
        let _e388 = step_[0u];
        let _e391 = step_[1u];
        let _e394 = size;
        let _e397 = limit;
        let _e399 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e386 + vec2<f32>(-(_e388), _e391)), (vec2(0.5f) / _e394), _e397));
        let _e401 = c_2;
        c_2 = (_e401 + _e399.xyz);
        let _e403 = uv_1;
        let _e405 = step_[0u];
        let _e407 = step_[1u];
        let _e411 = size;
        let _e414 = limit;
        let _e416 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e403 + vec2<f32>(_e405, -(_e407))), (vec2(0.5f) / _e411), _e414));
        let _e418 = c_2;
        c_2 = (_e418 + _e416.xyz);
        let _e420 = uv_1;
        let _e421 = step_;
        let _e423 = size;
        let _e426 = limit;
        let _e428 = textureSample(refractionColorTexture, refractionColorSampler, clamp((_e420 - _e421), (vec2(0.5f) / _e423), _e426));
        let _e430 = c_2;
        c_2 = (_e430 + _e428.xyz);
        let _e432 = c_2;
        c_2 = (_e432 * 0.2f);
    }
    let _e435 = surfaceMode[1u];
    if (_e435 > 0.5f) {
        let _e437 = c_2;
        local_1 = _e437;
    } else {
        let _e438 = c_2;
        param = _e438;
        let _e439 = srgbToLinear_u0028_vf3_u003b((&param));
        local_1 = _e439;
    }
    let _e440 = local_1;
    return _e440;
}

fn hazeColor_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_2: f32;

    let _e265 = unnamed.sun;
    let _e268 = unnamed.sun;
    if (dot(_e265.xyz, _e268.xyz) > 0.00000000000000000001f) {
        let _e272 = (*light);
        local_2 = (0.74f * (1f - pow(_e272, 4f)));
    } else {
        local_2 = 0f;
    }
    let _e276 = local_2;
    away = _e276;
    let _e278 = unnamed.fog;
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

    let _e271 = unnamed.fog[3u];
    if (_e271 <= 0f) {
        let _e273 = (*c_3);
        return _e273;
    }
    let _e274 = world_1;
    let _e276 = unnamed.camera;
    path = (_e274 - _e276.xyz);
    let _e279 = path;
    dist = length(_e279);
    let _e281 = path;
    let _e282 = dist;
    let _e287 = unnamed.sun;
    light_1 = max(0f, dot((_e281 / vec3(max(_e282, 0.001f))), _e287.xyz));
    let _e293 = unnamed.fog[3u];
    let _e295 = dist;
    let _e300 = world_1[1u];
    air = (1f - exp(((-(_e293) * max(0f, (_e295 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e300 * 0.05f)), 0f, 1f))))));
    let _e309 = light_1;
    param_1 = _e309;
    let _e310 = hazeColor_u0028_f1_u003b((&param_1));
    airColor = _e310;
    let _e311 = light_1;
    let _e314 = light_1;
    let _e319 = airColor;
    airColor = (_e319 + (vec3<f32>(1f, 0.725f, 0.386f) * ((0.42f * pow(_e311, 38f)) + (0.29f * pow(_e314, 7f)))));
    let _e321 = (*c_3);
    let _e322 = airColor;
    param_2 = _e322;
    let _e323 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e324 = air;
    return mix(_e321, _e323, vec3(_e324));
}

fn debugDraw_u0028_() -> i32 {
    let _e262 = mapRegion_1[3u];
    return (i32(_e262) >> u32(10i));
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, roughness_1: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_4: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_4 = vec3<f32>(0f, 0f, 0f);
    let _e275 = (*view);
    if (_e275 == 1i) {
        let _e277 = (*base);
        param_3 = _e277;
        let _e278 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_4 = _e278;
    } else {
        let _e279 = (*view);
        if (_e279 == 2i) {
            let _e281 = (*n_1);
            c_4 = clamp(((_e281 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e288 = (*view);
            if (_e288 == 3i) {
                let _e290 = (*roughness_1);
                c_4 = vec3(_e290);
            } else {
                let _e292 = (*view);
                if (_e292 == 4i) {
                    let _e294 = world_1;
                    let _e296 = unnamed.camera;
                    c_4 = vec3(clamp((1f - (log2((1f + distance(_e294, _e296.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e305 = (*view);
                    if (_e305 == 5i) {
                        let _e307 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e307 + 1i)) * 10368889u) & 16777215u);
                        let _e312 = id;
                        let _e316 = id;
                        let _e321 = id;
                        c_4 = (vec3<f32>(f32((_e312 >> u32(16i))), f32(((_e316 >> u32(8i)) & 255u)), f32((_e321 & 255u))) / vec3(255f));
                    } else {
                        let _e327 = (*view);
                        if (_e327 == 6i) {
                            let _e329 = (*direct);
                            param_4 = _e329;
                            let _e330 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_4 = _e330;
                        } else {
                            let _e331 = (*view);
                            if (_e331 == 7i) {
                                let _e333 = (*indirect);
                                param_5 = _e333;
                                let _e334 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_4 = _e334;
                            } else {
                                let _e335 = (*view);
                                if (_e335 == 8i) {
                                    let _e337 = (*reflection);
                                    param_6 = _e337;
                                    let _e338 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_4 = _e338;
                                } else {
                                    let _e339 = (*view);
                                    if (_e339 == 9i) {
                                        let _e341 = (*shadow);
                                        c_4 = vec3(_e341);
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
    let _e343 = c_4;
    return vec4<f32>(_e343.x, _e343.y, _e343.z, 1f);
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

    let _e275 = unnamed_1.weatherData[1i][3u];
    count = i32(_e275);
    let _e279 = unnamed_1.weatherData[2i];
    let _e284 = unnamed_1.weatherData[3i][3u];
    slant = (_e279.xy / vec2(max(_e284, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e288 = i;
        if (_e288 < 8i) {
            let _e290 = i;
            let _e291 = count;
            if (_e290 >= _e291) {
                break;
            }
            let _e293 = i;
            let _e298 = unnamed_1.weatherData[(4i + (2i * _e293))];
            lo = _e298.xyz;
            let _e300 = i;
            let _e305 = unnamed_1.weatherData[(5i + (2i * _e300))];
            hi = _e305.xyz;
            let _e308 = lo[1u];
            let _e310 = (*p)[1u];
            h = (_e308 - _e310);
            let _e312 = h;
            if (_e312 < 0f) {
                continue;
            }
            let _e314 = (*p);
            let _e316 = slant;
            let _e317 = h;
            q = (_e314.xz - (_e316 * _e317));
            let _e321 = q[0u];
            let _e323 = lo[0u];
            let _e326 = hi[0u];
            let _e328 = q[0u];
            let _e332 = q[1u];
            let _e334 = lo[2u];
            let _e337 = hi[2u];
            let _e339 = q[1u];
            inside = min(min((_e321 - _e323), (_e326 - _e328)), min((_e332 - _e334), (_e337 - _e339)));
            let _e343 = h;
            edge = (0.08f + (0.03f * _e343));
            let _e346 = cover;
            let _e347 = edge;
            let _e349 = edge;
            let _e350 = inside;
            cover = max(_e346, smoothstep(-(_e347), _e349, _e350));
            continue;
        } else {
            break;
        }
        continuing {
            let _e353 = i;
            i = (_e353 + 1i);
        }
    }
    let _e355 = cover;
    return _e355;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var open: f32;
    var param_7: vec3<f32>;

    let _e271 = unnamed_1.weatherData[1i][2u];
    flash = _e271;
    let _e272 = flash;
    if (NO_WEATHER || (_e272 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e275 = world_1;
    param_7 = _e275;
    let _e276 = shelterCover_u0028_vf3_u003b((&param_7));
    open = (1f - (0.75f * _e276));
    let _e279 = flash;
    let _e280 = open;
    let _e284 = unnamed_1.weatherData[3i];
    let _e287 = (*base_1);
    let _e289 = (*metallic);
    let _e292 = (*ao);
    let _e295 = (*n_2)[1u];
    return (((((_e284.xyz * (_e279 * _e280)) * _e287) * (1f - _e289)) * _e292) * (0.35f + (0.65f * max(_e295, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_2: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e263 = (*uv_2);
    let _e264 = (*pitch);
    let _e269 = (*pitch);
    return ((vec2(1f) + (_e263 * (_e264 - 2f))) / vec2(_e269));
}

fn pointFace_u0028_vf3_u003b(ray_1: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2589_: bool;

    let _e263 = (*ray_1);
    a = abs(_e263);
    let _e266 = a[0u];
    let _e268 = a[1u];
    let _e269 = (_e266 >= _e268);
    phi_2589_ = _e269;
    if _e269 {
        let _e271 = a[0u];
        let _e273 = a[2u];
        phi_2589_ = (_e271 >= _e273);
    }
    let _e276 = phi_2589_;
    if _e276 {
        let _e278 = (*ray_1)[0u];
        return select(1i, 0i, (_e278 >= 0f));
    }
    let _e282 = a[1u];
    let _e284 = a[2u];
    if (_e282 >= _e284) {
        let _e287 = (*ray_1)[1u];
        return select(3i, 2i, (_e287 >= 0f));
    }
    let _e291 = (*ray_1)[2u];
    return select(5i, 4i, (_e291 >= 0f));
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

    let _e271 = (*d_1);
    param_8 = _e271;
    let _e272 = pointFace_u0028_vf3_u003b((&param_8));
    face = _e272;
    let _e273 = face;
    if (_e273 < 2i) {
        let _e275 = face;
        if (_e275 == 0i) {
            let _e278 = (*d_1)[2u];
            local_3 = -(_e278);
        } else {
            let _e281 = (*d_1)[2u];
            local_3 = _e281;
        }
        let _e282 = local_3;
        let _e284 = (*d_1)[1u];
        let _e288 = (*d_1)[0u];
        st = (vec2<f32>(_e282, -(_e284)) / vec2(abs(_e288)));
    } else {
        let _e292 = face;
        if (_e292 < 4i) {
            let _e295 = (*d_1)[0u];
            let _e296 = face;
            if (_e296 == 2i) {
                let _e299 = (*d_1)[2u];
                local_4 = _e299;
            } else {
                let _e301 = (*d_1)[2u];
                local_4 = -(_e301);
            }
            let _e303 = local_4;
            let _e306 = (*d_1)[1u];
            st = (vec2<f32>(_e295, _e303) / vec2(abs(_e306)));
        } else {
            let _e310 = face;
            if (_e310 == 4i) {
                let _e313 = (*d_1)[0u];
                local_5 = _e313;
            } else {
                let _e315 = (*d_1)[0u];
                local_5 = -(_e315);
            }
            let _e317 = local_5;
            let _e319 = (*d_1)[1u];
            let _e323 = (*d_1)[2u];
            st = (vec2<f32>(_e317, -(_e319)) / vec2(abs(_e323)));
        }
    }
    let _e327 = face;
    let _e330 = st;
    param_9 = ((_e330 * 0.5f) + vec2(0.5f));
    let _e334 = (*pitch_1);
    param_10 = _e334;
    let _e335 = innerTile_u0028_vf2_u003b_f1_u003b((&param_9), (&param_10));
    return (vec2<f32>(f32(_e327), 0f) + _e335);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_5: f32;
    var s: f32;
    var param_11: vec3<f32>;
    var param_12: f32;

    let _e270 = unnamed_1.localLights[0i][2u];
    c_5 = _e270;
    let _e274 = unnamed_1.localLights[0i][3u];
    s = _e274;
    let _e275 = c_5;
    let _e277 = (*direction)[0u];
    let _e279 = s;
    let _e281 = (*direction)[2u];
    let _e285 = (*direction)[1u];
    let _e286 = s;
    let _e288 = (*direction)[0u];
    let _e290 = c_5;
    let _e292 = (*direction)[2u];
    param_11 = vec3<f32>(((_e275 * _e277) - (_e279 * _e281)), _e285, ((_e286 * _e288) + (_e290 * _e292)));
    let _e296 = (*pitch_2);
    param_12 = _e296;
    let _e297 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_11), (&param_12));
    return _e297;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e264 = (*face_1);
    let _e265 = (*layer);
    let _e270 = (*grid);
    let _e272 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e264 + vec2<f32>(0f, (6f + (8f * _e265)))) / _e270), 0f);
    return _e272.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_1: ptr<function, f32>, roughness_2: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e268 = (*roughness_2);
    row = (_e268 * 5f);
    let _e270 = (*face_2);
    let _e271 = row;
    let _e273 = (*layer_1);
    lo_1 = (_e270 + vec2<f32>(0f, (floor(_e271) + (8f * _e273))));
    let _e278 = (*face_2);
    let _e279 = row;
    let _e281 = (*layer_1);
    hi_1 = (_e278 + vec2<f32>(0f, (ceil(_e279) + (8f * _e281))));
    let _e286 = lo_1;
    let _e287 = (*grid_1);
    let _e289 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e286 / _e287), 0f);
    let _e291 = hi_1;
    let _e292 = (*grid_1);
    let _e294 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e291 / _e292), 0f);
    let _e296 = row;
    return mix(_e289.xyz, _e294.xyz, vec3(fract(_e296)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_1: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_6: vec3<f32>;

    let _e271 = (*i_1);
    let _e276 = unnamed_1.reflectionData[(4i + (2i * _e271))];
    center = _e276.xyz;
    let _e278 = (*i_1);
    let _e283 = unnamed_1.reflectionData[(5i + (2i * _e278))];
    extents = _e283.xyz;
    let _e285 = center;
    let _e286 = extents;
    let _e288 = (*p_1);
    low = ((_e285 - _e286) - _e288);
    let _e290 = center;
    let _e291 = extents;
    let _e293 = (*p_1);
    high = ((_e290 + _e291) - _e293);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e295 = axis;
        if (_e295 < 3i) {
            let _e297 = axis;
            let _e299 = (*r)[_e297];
            if (abs(_e299) >= 0.000001f) {
                let _e302 = t;
                let _e303 = axis;
                let _e305 = low[_e303];
                let _e306 = axis;
                let _e308 = (*r)[_e306];
                let _e310 = axis;
                let _e312 = high[_e310];
                let _e313 = axis;
                let _e315 = (*r)[_e313];
                t = min(_e302, max((_e305 / _e308), (_e312 / _e315)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e319 = axis;
            axis = (_e319 + 1i);
        }
    }
    let _e321 = t;
    if (_e321 < 100000000000000000000000000000f) {
        let _e323 = (*p_1);
        let _e324 = (*r);
        let _e325 = t;
        let _e329 = center;
        local_6 = ((_e323 + (_e324 * max(_e325, 0f))) - _e329);
    } else {
        let _e331 = (*r);
        local_6 = _e331;
    }
    let _e332 = local_6;
    return _e332;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_2: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size_1: vec4<f32>;
    var inside_1: vec3<f32>;
    var margin: f32;
    var local_7: f32;

    let _e268 = (*i_2);
    let _e273 = unnamed_1.reflectionData[(4i + (2i * _e268))];
    shape = _e273;
    let _e274 = (*i_2);
    let _e279 = unnamed_1.reflectionData[(5i + (2i * _e274))];
    size_1 = _e279;
    let _e280 = size_1;
    let _e282 = (*p_2);
    let _e283 = shape;
    inside_1 = (_e280.xyz - abs((_e282 - _e283.xyz)));
    let _e289 = inside_1[0u];
    let _e291 = inside_1[1u];
    let _e293 = inside_1[2u];
    margin = min(_e289, min(_e291, _e293));
    let _e296 = margin;
    if (_e296 <= 0f) {
        return 0f;
    }
    let _e299 = shape[3u];
    if (_e299 > 0f) {
        let _e301 = margin;
        let _e303 = shape[3u];
        local_7 = min((_e301 / _e303), 1f);
    } else {
        local_7 = 1f;
    }
    let _e306 = local_7;
    return _e306;
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4240_: bool;

    phi_4240_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e265 = unnamed_1.reflectionData[3i][0u];
        phi_4240_ = (_e265 < 0.5f);
    }
    let _e268 = phi_4240_;
    if _e268 {
        return 1f;
    }
    let _e269 = gl_FragCoord_1;
    let _e272 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e269.xy), 0i);
    return _e272.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_3: vec2<f32>;

    let _e263 = (*ndc_1);
    uv_3 = ((_e263.xy * 0.5f) + vec2(0.5f));
    let _e269 = uv_3[1u];
    uv_3[1u] = (1f - _e269);
    let _e272 = uv_3;
    return _e272;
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
    var phi_3643_: bool;
    var phi_3650_: bool;
    var phi_3658_: bool;
    var phi_3665_: bool;
    var phi_3770_: bool;
    var phi_3791_: bool;

    let _e316 = unnamed_1.reflectionData[0i];
    settings = _e316;
    let _e319 = unnamed_1.reflectionData[1i];
    history = _e319;
    phi_3643_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e324 = unnamed_1.reflectionData[3i][1u];
        phi_3643_ = (_e324 < 0.5f);
    }
    let _e327 = phi_3643_;
    phi_3650_ = _e327;
    if !(_e327) {
        let _e330 = history[2u];
        phi_3650_ = (_e330 < 0.5f);
    }
    let _e333 = phi_3650_;
    phi_3658_ = _e333;
    if !(_e333) {
        let _e335 = (*roughness_3);
        let _e337 = history[0u];
        phi_3658_ = (_e335 >= _e337);
    }
    let _e340 = phi_3658_;
    phi_3665_ = _e340;
    if !(_e340) {
        let _e343 = settings[0u];
        phi_3665_ = (_e343 <= 0f);
    }
    let _e346 = phi_3665_;
    if _e346 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e347 = (*v_1);
    let _e349 = (*n_3);
    r_1 = reflect(-(_e347), _e349);
    let _e352 = settings[1u];
    reach_1 = _e352;
    let _e354 = settings[3u];
    thickness = _e354;
    let _e356 = settings[2u];
    steps = i32(_e356);
    let _e359 = unnamed.camera;
    let _e361 = world_1;
    eyeDistance = distance(_e359.xyz, _e361);
    let _e363 = world_1;
    let _e364 = (*n_3);
    let _e365 = eyeDistance;
    start = (_e363 + (_e364 * max(0.01f, (0.002f * _e365))));
    last = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e370 = k;
        if (_e370 <= 64i) {
            let _e372 = k;
            let _e373 = steps;
            if (_e372 > _e373) {
                break;
            }
            let _e375 = k;
            let _e377 = steps;
            f = (f32(_e375) / f32(_e377));
            let _e380 = reach_1;
            let _e381 = f;
            let _e383 = f;
            t_1 = ((_e380 * _e381) * _e383);
            let _e385 = start;
            let _e386 = r_1;
            let _e387 = t_1;
            q_1 = (_e385 + (_e386 * _e387));
            let _e392 = unnamed_1.reflectionMatrices[0i];
            let _e393 = q_1;
            clip = (_e392 * vec4<f32>(_e393.x, _e393.y, _e393.z, 1f));
            let _e400 = clip[3u];
            if (_e400 <= 0f) {
                break;
            }
            let _e402 = clip;
            let _e405 = clip[3u];
            ndc_2 = (_e402.xyz / vec3(_e405));
            let _e408 = ndc_2;
            let _e412 = any((abs(_e408.xy) > vec2<f32>(1f, 1f)));
            phi_3770_ = _e412;
            if !(_e412) {
                let _e415 = ndc_2[2u];
                phi_3770_ = (_e415 > 1f);
            }
            let _e418 = phi_3770_;
            if _e418 {
                break;
            }
            let _e419 = ndc_2;
            param_13 = _e419;
            let _e420 = historyUV_u0028_vf3_u003b((&param_13));
            let _e421 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e420, 0f);
            d_2 = _e421.x;
            let _e423 = d_2;
            let _e424 = (_e423 < 0.9999998f);
            phi_3791_ = _e424;
            if _e424 {
                let _e425 = d_2;
                let _e427 = ndc_2[2u];
                phi_3791_ = (_e425 < _e427);
            }
            let _e430 = phi_3791_;
            if _e430 {
                let _e433 = unnamed_1.reflectionMatrices[1i];
                let _e434 = ndc_2;
                let _e435 = _e434.xy;
                let _e436 = d_2;
                h_1 = (_e433 * vec4<f32>(_e435.x, _e435.y, _e436, 1f));
                let _e442 = unnamed.camera;
                let _e444 = q_1;
                let _e447 = unnamed.camera;
                let _e449 = h_1;
                let _e452 = h_1[3u];
                gap_1 = (distance(_e442.xyz, _e444) - distance(_e447.xyz, (_e449.xyz / vec3(_e452))));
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
            let _e480 = unnamed_1.reflectionMatrices[0i];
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
    let _e511 = unnamed_1.reflectionMatrices[0i];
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
    let _e537 = unnamed_1.reflectionMatrices[1i];
    let _e538 = ndc_4;
    let _e539 = _e538.xy;
    let _e540 = d_4;
    h_2 = (_e537 * vec4<f32>(_e539.x, _e539.y, _e540, 1f));
    let _e545 = h_2;
    let _e548 = h_2[3u];
    hit_1 = (_e545.xyz / vec3(_e548));
    let _e553 = unnamed_1.reflectionMatrices[2i];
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
    let _e583 = unnamed_1.reflectionMatrices[3i];
    let _e584 = previous;
    let _e585 = _e584.xy;
    let _e586 = pd;
    ph = (_e583 * vec4<f32>(_e585.x, _e585.y, _e586, 1f));
    let _e591 = thickness;
    let _e594 = unnamed.camera;
    let _e596 = hit_1;
    tolerance = max((0.5f * _e591), (0.02f * distance(_e594.xyz, _e596)));
    let _e600 = ph;
    let _e603 = ph[3u];
    let _e606 = hit_1;
    let _e608 = tolerance;
    if (distance((_e600.xyz / vec3(_e603)), _e606) > _e608) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e610 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e610));
    let _e613 = size_2;
    limit_1 = (vec2(1f) - (vec2(0.5f) / _e613));
    let _e618 = back;
    let _e619 = size_2;
    let _e622 = limit_1;
    let _e624 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e618, (vec2(0.5f) / _e619), _e622), 0f);
    c_6 = _e624.xyz;
    let _e626 = (*roughness_3);
    let _e627 = (*roughness_3);
    let _e629 = hi_2;
    let _e632 = unnamed.camera;
    let _e634 = hit_1;
    spread = min((((_e626 * _e627) * _e629) / max(distance(_e632.xyz, _e634), 0.1f)), 0.05f);
    let _e639 = spread;
    let _e641 = size_2[1u];
    if ((_e639 * _e641) >= 1f) {
        let _e644 = spread;
        let _e646 = size_2[1u];
        let _e649 = size_2[0u];
        let _e651 = spread;
        o = vec2<f32>(((_e644 * _e646) / _e649), _e651);
        let _e653 = back;
        let _e654 = o;
        let _e656 = size_2;
        let _e659 = limit_1;
        let _e661 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e653 + _e654), (vec2(0.5f) / _e656), _e659), 0f);
        let _e663 = c_6;
        c_6 = (_e663 + _e661.xyz);
        let _e665 = back;
        let _e666 = o;
        let _e668 = size_2;
        let _e671 = limit_1;
        let _e673 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e665 - _e666), (vec2(0.5f) / _e668), _e671), 0f);
        let _e675 = c_6;
        c_6 = (_e675 + _e673.xyz);
        let _e677 = back;
        let _e679 = o[0u];
        let _e681 = o[1u];
        let _e685 = size_2;
        let _e688 = limit_1;
        let _e690 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e677 + vec2<f32>(_e679, -(_e681))), (vec2(0.5f) / _e685), _e688), 0f);
        let _e692 = c_6;
        c_6 = (_e692 + _e690.xyz);
        let _e694 = back;
        let _e696 = o[0u];
        let _e699 = o[1u];
        let _e702 = size_2;
        let _e705 = limit_1;
        let _e707 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e694 + vec2<f32>(-(_e696), _e699)), (vec2(0.5f) / _e702), _e705), 0f);
        let _e709 = c_6;
        c_6 = (_e709 + _e707.xyz);
        let _e711 = c_6;
        c_6 = (_e711 * 0.2f);
    }
    let _e714 = surfaceMode[1u];
    if (_e714 < 0.5f) {
        let _e716 = c_6;
        param_17 = _e716;
        let _e717 = srgbToLinear_u0028_vf3_u003b((&param_17));
        c_6 = _e717;
    }
    let _e720 = unnamed.sun[3u];
    let _e722 = c_6;
    c_6 = (_e722 / vec3(max(_e720, 0.000001f)));
    let _e725 = uv_4;
    let _e726 = uv_4;
    let _e730 = back;
    let _e731 = back;
    edge_1 = min(min(_e725, (vec2(1f) - _e726)), min(_e730, (vec2(1f) - _e731)));
    let _e737 = edge_1[0u];
    let _e739 = edge_1[1u];
    confidence = smoothstep(0f, 0.06f, min(_e737, _e739));
    let _e742 = hi_2;
    let _e743 = reach_1;
    let _e747 = confidence;
    confidence = (_e747 * (1f - smoothstep(0.75f, 1f, (_e742 / _e743))));
    let _e750 = history[0u];
    let _e753 = history[0u];
    let _e754 = (*roughness_3);
    let _e757 = confidence;
    confidence = (_e757 * (1f - smoothstep((0.7f * _e750), _e753, _e754)));
    let _e759 = r_1;
    let _e760 = (*v_1);
    let _e764 = confidence;
    confidence = (_e764 * (1f - smoothstep(0.55f, 0.9f, dot(_e759, _e760))));
    let _e766 = c_6;
    let _e767 = max(_e766, vec3<f32>(0f, 0f, 0f));
    let _e768 = confidence;
    let _e770 = settings[0u];
    return vec4<f32>(_e767.x, _e767.y, _e767.z, (_e768 * _e770));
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

    let _e327 = unnamed_1.localLights[0i][1u];
    intensity = _e327;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e328 = (*n_4);
    param_18 = _e328;
    let _e329 = (*v_2);
    param_19 = _e329;
    let _e330 = (*roughness_4);
    param_20 = _e330;
    let _e331 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_18), (&param_19), (&param_20));
    traced = _e331;
    let _e332 = screenOcclusion_u0028_();
    let _e333 = (*ao_1);
    (*ao_1) = (_e333 * _e332);
    let _e335 = intensity;
    if (_e335 < 0f) {
        let _e337 = (*base_2);
        let _e339 = (*metallic_1);
        ambient = ((_e337 * 0.12f) * (1f - _e339));
        let _e343 = traced[3u];
        if (_e343 > 0f) {
            let _e345 = (*n_4);
            let _e346 = (*v_2);
            nv = clamp(dot(_e345, _e346), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e349 = (*roughness_4);
            let _e350 = c0_;
            let _e352 = c1_;
            q_2 = ((_e350 * _e349) + _e352);
            let _e355 = q_2[0u];
            let _e357 = q_2[0u];
            let _e359 = nv;
            let _e364 = q_2[0u];
            let _e367 = q_2[1u];
            a004_ = ((min((_e355 * _e357), exp2((-9.28f * _e359))) * _e364) + _e367);
            let _e369 = a004_;
            let _e371 = q_2;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e369) + _e371.zw);
            let _e374 = traced;
            let _e377 = traced[3u];
            let _e379 = (*base_2);
            let _e380 = (*metallic_1);
            let _e384 = ab[0u];
            let _e387 = ab[1u];
            let _e391 = (*ao_1);
            (*reflection_1) = (((_e374.xyz * _e377) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e379, vec3(_e380)) * _e384) + vec3(_e387))) * _e391);
        }
        let _e393 = ambient;
        let _e394 = (*ao_1);
        let _e396 = (*reflection_1);
        return ((_e393 * _e394) + _e396);
    }
    let _e401 = unnamed_1.reflectionData[2i][1u];
    layers = max(_e401, 1f);
    let _e403 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e403));
    let _e406 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e406).x) / 6f);
    let _e411 = (*v_2);
    let _e413 = (*n_4);
    r_2 = reflect(-(_e411), _e413);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e418 = unnamed_1.reflectionData[2i][0u];
    probes = i32(_e418);
    if NO_PROBES {
        probes = 0i;
    }
    i_3 = 0i;
    loop {
        let _e420 = i_3;
        if (_e420 < 4i) {
            let _e422 = i_3;
            let _e423 = probes;
            let _e425 = rest;
            if ((_e422 >= _e423) || (_e425 <= 0f)) {
                break;
            }
            let _e428 = i_3;
            param_21 = _e428;
            let _e429 = world_1;
            param_22 = _e429;
            let _e430 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_21), (&param_22));
            let _e431 = rest;
            w = min(_e430, _e431);
            let _e433 = w;
            if (_e433 <= 0f) {
                continue;
            }
            let _e435 = w;
            let _e436 = i_3;
            let _e442 = unnamed_1.reflectionData[(5i + (2i * _e436))][3u];
            scale = (_e435 * _e442);
            let _e444 = scale;
            let _e445 = i_3;
            param_23 = _e445;
            let _e446 = world_1;
            param_24 = _e446;
            let _e447 = r_2;
            param_25 = _e447;
            let _e448 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_23), (&param_24), (&param_25));
            param_26 = _e448;
            let _e449 = pitch_3;
            param_27 = _e449;
            let _e450 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_26), (&param_27));
            let _e451 = i_3;
            param_28 = _e450;
            param_29 = f32((_e451 + 1i));
            let _e454 = (*roughness_4);
            param_30 = _e454;
            let _e455 = grid_2;
            param_31 = _e455;
            let _e456 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_28), (&param_29), (&param_30), (&param_31));
            let _e458 = prefiltered;
            prefiltered = (_e458 + (_e456 * _e444));
            let _e460 = scale;
            let _e461 = (*n_4);
            param_32 = _e461;
            let _e462 = pitch_3;
            param_33 = _e462;
            let _e463 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_32), (&param_33));
            let _e464 = i_3;
            param_34 = _e463;
            param_35 = f32((_e464 + 1i));
            let _e467 = grid_2;
            param_36 = _e467;
            let _e468 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_34), (&param_35), (&param_36));
            let _e470 = irradianceOverPi;
            irradianceOverPi = (_e470 + (_e468 * _e460));
            let _e472 = w;
            let _e473 = rest;
            rest = (_e473 - _e472);
            continue;
        } else {
            break;
        }
        continuing {
            let _e475 = i_3;
            i_3 = (_e475 + 1i);
        }
    }
    let _e477 = rest;
    if (_e477 > 0f) {
        let _e479 = rest;
        let _e480 = intensity;
        let _e482 = r_2;
        param_37 = _e482;
        let _e483 = pitch_3;
        param_38 = _e483;
        let _e484 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_37), (&param_38));
        param_39 = _e484;
        param_40 = 0f;
        let _e485 = (*roughness_4);
        param_41 = _e485;
        let _e486 = grid_2;
        param_42 = _e486;
        let _e487 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_39), (&param_40), (&param_41), (&param_42));
        let _e489 = prefiltered;
        prefiltered = (_e489 + (_e487 * (_e479 * _e480)));
        let _e491 = rest;
        let _e492 = intensity;
        let _e494 = (*n_4);
        param_43 = _e494;
        let _e495 = pitch_3;
        param_44 = _e495;
        let _e496 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_43), (&param_44));
        param_45 = _e496;
        param_46 = 0f;
        let _e497 = grid_2;
        param_47 = _e497;
        let _e498 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_45), (&param_46), (&param_47));
        let _e500 = irradianceOverPi;
        irradianceOverPi = (_e500 + (_e498 * (_e491 * _e492)));
    }
    let _e502 = prefiltered;
    let _e503 = traced;
    let _e506 = traced[3u];
    prefiltered = mix(_e502, _e503.xyz, vec3(_e506));
    let _e509 = (*n_4);
    let _e510 = (*v_2);
    let _e513 = (*roughness_4);
    param_48 = vec2<f32>(clamp(dot(_e509, _e510), 0f, 1f), _e513);
    let _e515 = pitch_3;
    param_49 = _e515;
    let _e516 = innerTile_u0028_vf2_u003b_f1_u003b((&param_48), (&param_49));
    lut = _e516;
    let _e517 = lut;
    let _e519 = grid_2;
    let _e521 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e517 + vec2<f32>(0f, 7f)) / _e519), 0f);
    ab_1 = _e521.xy;
    let _e523 = (*base_2);
    let _e524 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e523, vec3(_e524));
    let _e527 = f0_;
    let _e529 = ab_1[0u];
    let _e532 = ab_1[1u];
    f_1 = ((_e527 * _e529) + vec3(_e532));
    let _e535 = (*ao_1);
    let _e536 = prefiltered;
    let _e538 = f_1;
    (*reflection_1) = ((_e536 * _e535) * _e538);
    let _e540 = (*reflection_1);
    let _e541 = (*ao_1);
    let _e542 = irradianceOverPi;
    let _e544 = (*base_2);
    let _e546 = (*metallic_1);
    let _e549 = f_1;
    return (_e540 + ((((_e542 * _e541) * _e544) * (1f - _e546)) * (vec3(1f) - _e549)));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v_3: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_8: vec3<f32>;

    let _e265 = (*v_3);
    let _e266 = (*v_3);
    length2_ = dot(_e265, _e266);
    let _e268 = length2_;
    if (_e268 > 0.00000000000000000001f) {
        let _e270 = (*v_3);
        let _e271 = length2_;
        local_8 = (_e270 * inverseSqrt(_e271));
    } else {
        let _e274 = (*fallback);
        local_8 = _e274;
    }
    let _e275 = local_8;
    return _e275;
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
    var phi_2746_: bool;
    var phi_2757_: bool;

    let _e292 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e292));
    let _e295 = size_3;
    tile = (_e295 / vec2<f32>(6f, 4f));
    let _e297 = (*distanceToLight);
    let _e300 = tile[0u];
    footprint = ((2f * _e297) / _e300);
    let _e302 = (*spot);
    if _e302 {
        let _e303 = (*outerCos);
        let _e304 = (*outerCos);
        let _e309 = (*outerCos);
        let _e313 = footprint;
        footprint = (_e313 * min(1f, (sqrt(max(0f, (1f - (_e303 * _e304)))) / max(0.001f, _e309))));
    }
    let _e315 = surfaceNormal_1;
    param_50 = _e315;
    param_51 = vec3<f32>(0f, 1f, 0f);
    let _e316 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_50), (&param_51));
    normal = _e316;
    let _e317 = normal;
    let _e318 = (*l);
    nl = dot(_e317, _e318);
    let _e320 = nl;
    if (_e320 < 0f) {
        let _e322 = normal;
        normal = -(_e322);
    }
    let _e324 = world_1;
    let _e325 = footprint;
    let _e326 = normal;
    let _e327 = nl;
    let _e328 = nl;
    let _e334 = (*l);
    receiver = (_e324 + (((_e326 * sqrt(max(0f, (1f - (_e327 * _e328))))) + (_e334 * 0.125f)) * _e325));
    let _e339 = (*spot);
    if _e339 {
        local_9 = 0i;
    } else {
        let _e340 = receiver;
        let _e341 = (*position);
        param_52 = (_e340 - _e341);
        let _e343 = pointFace_u0028_vf3_u003b((&param_52));
        local_9 = _e343;
    }
    let _e344 = local_9;
    face_3 = _e344;
    let _e345 = (*slot);
    let _e347 = face_3;
    let _e351 = unnamed_1.localMatrices[((6i * _e345) + _e347)];
    let _e352 = receiver;
    clip_3 = (_e351 * vec4<f32>(_e352.x, _e352.y, _e352.z, 1f));
    let _e359 = clip_3[3u];
    if (_e359 <= 0f) {
        return 1f;
    }
    let _e361 = clip_3;
    let _e364 = clip_3[3u];
    p_3 = (_e361.xyz / vec3(_e364));
    let _e368 = p_3[2u];
    let _e369 = (_e368 < 0f);
    phi_2746_ = _e369;
    if !(_e369) {
        let _e372 = p_3[2u];
        phi_2746_ = (_e372 > 1f);
    }
    let _e375 = phi_2746_;
    phi_2757_ = _e375;
    if !(_e375) {
        let _e377 = p_3;
        phi_2757_ = any((abs(_e377.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e383 = phi_2757_;
    if _e383 {
        return 1f;
    }
    let _e384 = p_3;
    uv_5 = ((_e384.xy * 0.5f) + vec2(0.5f));
    let _e390 = uv_5[1u];
    uv_5[1u] = (1f - _e390);
    let _e393 = uv_5;
    let _e394 = tile;
    texel = ((_e393 * _e394) - vec2(0.5f));
    let _e398 = texel;
    first = (floor(_e398) + vec2(0.5f));
    let _e402 = tile;
    let _e403 = face_3;
    let _e405 = (*slot);
    origin = (_e402 * vec2<f32>(f32(_e403), f32(_e405)));
    let _e409 = origin;
    let _e410 = first;
    let _e411 = tile;
    let _e416 = size_3;
    lo_3 = ((_e409 + clamp(_e410, vec2<f32>(0.5f, 0.5f), (_e411 - vec2(0.5f)))) / _e416);
    let _e418 = origin;
    let _e419 = first;
    let _e422 = tile;
    let _e427 = size_3;
    hi_3 = ((_e418 + clamp((_e419 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e422 - vec2(0.5f)))) / _e427);
    let _e429 = texel;
    f_2 = fract(_e429);
    let _e432 = p_3[2u];
    z = (_e432 - 0.0000005f);
    let _e434 = z;
    let _e435 = lo_3;
    let _e436 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e435, 0f);
    a_1 = step(_e434, _e436.x);
    let _e439 = z;
    let _e441 = hi_3[0u];
    let _e443 = lo_3[1u];
    let _e445 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e441, _e443), 0f);
    b = step(_e439, _e445.x);
    let _e448 = z;
    let _e450 = lo_3[0u];
    let _e452 = hi_3[1u];
    let _e454 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e450, _e452), 0f);
    c_7 = step(_e448, _e454.x);
    let _e457 = z;
    let _e458 = hi_3;
    let _e459 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e458, 0f);
    d_5 = step(_e457, _e459.x);
    let _e462 = a_1;
    let _e463 = b;
    let _e465 = f_2[0u];
    let _e467 = c_7;
    let _e468 = d_5;
    let _e470 = f_2[0u];
    let _e473 = f_2[1u];
    return mix(mix(_e462, _e463, _e465), mix(_e467, _e468, _e470), _e473);
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e262 = (*index);
    let _e264 = (*index);
    let _e268 = textureLoad(localLightDataTexture, vec2<i32>((_e262 & 255i), (_e264 >> u32(8i))), 0i);
    return _e268;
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

    let _e284 = (*v_4);
    let _e285 = (*l_1);
    param_53 = (_e284 + _e285);
    let _e287 = (*n_5);
    param_54 = _e287;
    let _e288 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_53), (&param_54));
    h_3 = _e288;
    let _e289 = (*n_5);
    let _e290 = (*l_1);
    nl_1 = clamp(dot(_e289, _e290), 0f, 1f);
    let _e293 = (*n_5);
    let _e294 = (*v_4);
    nv_1 = clamp(dot(_e293, _e294), 0f, 1f);
    let _e297 = (*n_5);
    let _e298 = h_3;
    nh = clamp(dot(_e297, _e298), 0f, 1f);
    let _e301 = (*v_4);
    let _e302 = h_3;
    vh = clamp(dot(_e301, _e302), 0f, 1f);
    let _e305 = (*roughness_5);
    let _e306 = (*roughness_5);
    alpha = (_e305 * _e306);
    let _e308 = alpha;
    let _e309 = alpha;
    a2_ = (_e308 * _e309);
    let _e311 = nh;
    let _e312 = nh;
    let _e315 = a2_;
    let _e316 = nh;
    let _e318 = nh;
    f_3 = ((1f - (_e311 * _e312)) + ((_e315 * _e316) * _e318));
    let _e321 = a2_;
    let _e322 = f_3;
    let _e324 = f_3;
    distribution = (_e321 / ((3.1415927f * _e322) * _e324));
    let _e327 = nl_1;
    let _e328 = nv_1;
    let _e329 = nv_1;
    let _e331 = a2_;
    let _e334 = a2_;
    let _e338 = nv_1;
    let _e339 = nl_1;
    let _e340 = nl_1;
    let _e342 = a2_;
    let _e345 = a2_;
    smith = ((_e327 * sqrt((((_e328 * _e329) * (1f - _e331)) + _e334))) + (_e338 * sqrt((((_e339 * _e340) * (1f - _e342)) + _e345))));
    let _e350 = smith;
    if (_e350 > 0f) {
        let _e352 = distribution;
        let _e353 = smith;
        local_10 = (_e352 * (0.5f / _e353));
    } else {
        local_10 = 0f;
    }
    let _e356 = local_10;
    specular = _e356;
    let _e357 = vh;
    schlick = pow((1f - _e357), 5f);
    let _e360 = (*base_3);
    let _e363 = specular;
    let _e365 = schlick;
    dielectric = mix((_e360 / vec3(3.1415927f)), vec3(_e363), vec3((0.04f + (0.96f * _e365))));
    let _e370 = (*base_3);
    let _e371 = schlick;
    let _e374 = specular;
    metal = (mix(_e370, vec3<f32>(1f, 1f, 1f), vec3(_e371)) * _e374);
    let _e376 = nl_1;
    let _e378 = dielectric;
    let _e379 = metal;
    let _e380 = (*metallic_2);
    return (mix(_e378, _e379, vec3(_e380)) * (3.1415927f * _e376));
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_4: ptr<function, vec3<f32>>, n_6: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>) -> f32 {
    var reach_2: f32;
    var size_4: vec2<f32>;
    var origin_1: vec4<f32>;
    var delta: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight: f32;
    var plane: vec3<f32>;
    var area: f32;
    var local_11: vec3<f32>;
    var clearance: f32;
    var start_1: vec4<f32>;
    var k_2: i32;
    var t_2: f32;
    var clip_4: vec4<f32>;
    var ndc_5: vec3<f32>;
    var uv_6: vec2<f32>;
    var center_1: vec2<f32>;
    var d_6: f32;
    var offset: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_3: vec3<f32>;
    var gap_2: f32;
    var phi_1402_: bool;
    var phi_1448_: bool;
    var phi_1580_: bool;
    var phi_1587_: bool;

    let _e294 = unnamed_1.cascadeSettings[2u];
    reach_2 = _e294;
    let _e295 = reach_2;
    let _e297 = (NO_CONTACT_SHADOWS || (_e295 <= 0f));
    phi_1402_ = _e297;
    if !(_e297) {
        let _e299 = (*n_6);
        let _e300 = (*l_2);
        phi_1402_ = (dot(_e299, _e300) <= 0f);
    }
    let _e304 = phi_1402_;
    if _e304 {
        return 1f;
    }
    let _e305 = textureDimensions(sceneDepthTexture, 0i);
    size_4 = vec2<f32>(vec2<i32>(_e305));
    let _e309 = unnamed_1.cameraViewProjection;
    let _e310 = (*p_4);
    origin_1 = (_e309 * vec4<f32>(_e310.x, _e310.y, _e310.z, 1f));
    let _e317 = unnamed_1.cameraViewProjection;
    let _e318 = (*l_2);
    let _e319 = reach_2;
    let _e320 = (_e318 * _e319);
    delta = (_e317 * vec4<f32>(_e320.x, _e320.y, _e320.z, 0f));
    let _e326 = origin_1;
    let _e327 = delta;
    end = (_e326 + _e327);
    let _e330 = origin_1[3u];
    let _e331 = (_e330 <= 0f);
    phi_1448_ = _e331;
    if !(_e331) {
        let _e334 = end[3u];
        phi_1448_ = (_e334 <= 0f);
    }
    let _e337 = phi_1448_;
    if _e337 {
        return 1f;
    }
    let _e338 = origin_1;
    let _e341 = origin_1[3u];
    screen = (_e338.xy / vec2(_e341));
    let _e344 = end;
    let _e347 = end[3u];
    let _e350 = screen;
    let _e352 = size_4;
    pixels = length((((_e344.xy / vec2(_e347)) - _e350) * (_e352 * 0.5f)));
    let _e356 = pixels;
    if (_e356 <= 1f) {
        return 1f;
    }
    let _e358 = pixels;
    weight = smoothstep(1f, 4f, _e358);
    let _e360 = (*dpdx_);
    let _e361 = (*dpdy_);
    plane = cross(_e360, _e361);
    let _e363 = plane;
    let _e364 = plane;
    area = dot(_e363, _e364);
    let _e366 = area;
    if (_e366 > 0.00000000000000000001f) {
        let _e368 = plane;
        let _e369 = area;
        local_11 = (_e368 * inverseSqrt(_e369));
    } else {
        let _e372 = (*n_6);
        local_11 = _e372;
    }
    let _e373 = local_11;
    plane = _e373;
    let _e374 = plane;
    let _e375 = (*l_2);
    if (dot(_e374, _e375) < 0f) {
        let _e378 = plane;
        plane = -(_e378);
    }
    let _e380 = reach_2;
    let _e382 = (*dpdx_);
    let _e384 = (*dpdy_);
    clearance = max((0.01f * _e380), (0.1f * min(length(_e382), length(_e384))));
    let _e389 = origin_1;
    let _e391 = unnamed_1.cameraViewProjection;
    let _e392 = plane;
    let _e393 = reach_2;
    let _e395 = (_e392 * (0.02f * _e393));
    start_1 = (_e389 + (_e391 * vec4<f32>(_e395.x, _e395.y, _e395.z, 0f)));
    k_2 = 1i;
    loop {
        let _e402 = k_2;
        if (_e402 <= 8i) {
            let _e404 = k_2;
            t_2 = (f32(_e404) / 8f);
            let _e407 = start_1;
            let _e408 = delta;
            let _e409 = t_2;
            clip_4 = (_e407 + (_e408 * _e409));
            let _e413 = clip_4[3u];
            if (_e413 <= 0f) {
                break;
            }
            let _e415 = clip_4;
            let _e418 = clip_4[3u];
            ndc_5 = (_e415.xyz / vec3(_e418));
            let _e421 = ndc_5;
            let _e425 = any((abs(_e421.xy) > vec2<f32>(1f, 1f)));
            phi_1580_ = _e425;
            if !(_e425) {
                let _e428 = ndc_5[2u];
                phi_1580_ = (_e428 < 0f);
            }
            let _e431 = phi_1580_;
            phi_1587_ = _e431;
            if !(_e431) {
                let _e434 = ndc_5[2u];
                phi_1587_ = (_e434 > 1f);
            }
            let _e437 = phi_1587_;
            if _e437 {
                break;
            }
            let _e438 = ndc_5;
            let _e443 = size_4;
            let _e445 = size_4;
            let _e452 = size_4;
            uv_6 = ((floor(clamp((((_e438.xy * 0.5f) + vec2(0.5f)) * _e443), vec2<f32>(0f, 0f), (_e445 - vec2(1f)))) + vec2(0.5f)) / _e452);
            let _e454 = uv_6;
            center_1 = ((_e454 * 2f) - vec2(1f));
            let _e459 = uv_6[1u];
            uv_6[1u] = (1f - _e459);
            let _e462 = uv_6;
            let _e463 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e462, 0f);
            d_6 = _e463.x;
            let _e465 = d_6;
            let _e467 = ndc_5[2u];
            if (_e465 >= _e467) {
                continue;
            }
            let _e469 = uv_6;
            let _e470 = size_4;
            let _e472 = gl_FragCoord_1;
            offset = ((_e469 * _e470) - _e472.xy);
            let _e476 = gl_FragCoord_1[2u];
            let _e477 = (*depthSlope);
            let _e478 = offset;
            expected = (_e476 + dot(_e477, _e478));
            let _e481 = d_6;
            let _e482 = expected;
            let _e486 = offset[0u];
            let _e490 = offset[1u];
            if (abs((_e481 - _e482)) <= (0.0000004f * ((1f + abs(_e486)) + abs(_e490)))) {
                continue;
            }
            let _e496 = unnamed_1.cameraInverse;
            let _e497 = center_1;
            let _e498 = d_6;
            hit_2 = (_e496 * vec4<f32>(_e497.x, _e497.y, _e498, 1f));
            let _e504 = hit_2[3u];
            let _e505 = hit_2;
            let _e508 = (_e505.xyz / vec3(_e504));
            hit_2[0u] = _e508.x;
            hit_2[1u] = _e508.y;
            hit_2[2u] = _e508.z;
            let _e515 = hit_2;
            let _e517 = (*p_4);
            let _e519 = plane;
            let _e521 = clearance;
            if (dot((_e515.xyz - _e517), _e519) <= _e521) {
                continue;
            }
            let _e523 = (*p_4);
            let _e524 = plane;
            let _e526 = (*l_2);
            let _e527 = t_2;
            let _e530 = reach_2;
            q_3 = (_e523 + (((_e524 * 0.02f) + (_e526 * _e527)) * _e530));
            let _e534 = unnamed.camera;
            let _e536 = q_3;
            let _e539 = unnamed.camera;
            let _e541 = hit_2;
            gap_2 = (distance(_e534.xyz, _e536) - distance(_e539.xyz, _e541.xyz));
            let _e545 = gap_2;
            let _e546 = reach_2;
            let _e549 = gap_2;
            let _e550 = reach_2;
            if ((_e545 > (0.01f * _e546)) && (_e549 < _e550)) {
                let _e553 = k_2;
                let _e557 = weight;
                return mix(1f, (f32((_e553 - 1i)) / 8f), _e557);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e559 = k_2;
            k_2 = (_e559 + 1i);
        }
    }
    return 1f;
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_4: ptr<function, i32>, p_5: ptr<function, vec3<f32>>, n_7: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var texel_1: f32;
    var count_1: f32;
    var size_5: f32;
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
    var local_12: vec2<f32>;
    var limit_2: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_5: f32;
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

    let _e321 = (*i_4);
    let _e324 = unnamed_1.cascadeTexels[_e321];
    texel_1 = _e324;
    let _e327 = unnamed_1.cascadeView[3u];
    count_1 = _e327;
    let _e328 = textureDimensions(shadowMapTexture, 0i);
    size_5 = f32(vec2<i32>(_e328).y);
    let _e334 = unnamed_1.cascadeSettings[1u];
    let _e335 = texel_1;
    let _e336 = size_5;
    let _e339 = size_5;
    radius = max((_e334 / (_e335 * _e336)), (1.5f / _e339));
    let _e342 = (*i_4);
    let _e345 = unnamed_1.cascadeMatrices[_e342];
    m = _e345;
    let _e346 = m;
    let _e347 = (*p_5);
    let _e348 = (*n_7);
    let _e349 = texel_1;
    let _e352 = (_e347 + (_e348 * (1.4f * _e349)));
    c_8 = (_e346 * vec4<f32>(_e352.x, _e352.y, _e352.z, 1f));
    let _e358 = m;
    let _e359 = (*dpdx_1);
    ex = (_e358 * vec4<f32>(_e359.x, _e359.y, _e359.z, 0f)).xyz;
    let _e366 = m;
    let _e367 = (*dpdy_1);
    ey = (_e366 * vec4<f32>(_e367.x, _e367.y, _e367.z, 0f)).xyz;
    let _e374 = ex;
    ux = (_e374.xy * 0.5f);
    let _e377 = ey;
    uy = (_e377.xy * 0.5f);
    let _e380 = c_8;
    uv_7 = ((_e380.xy * 0.5f) + vec2(0.5f));
    let _e386 = uv_7[1u];
    uv_7[1u] = (1f - _e386);
    let _e390 = ux[1u];
    ux[1u] = -(_e390);
    let _e394 = uy[1u];
    uy[1u] = -(_e394);
    let _e398 = ux[0u];
    let _e400 = uy[1u];
    let _e403 = ux[1u];
    let _e405 = uy[0u];
    det = ((_e398 * _e400) - (_e403 * _e405));
    let _e408 = det;
    if (abs(_e408) > 0.00000000000001f) {
        let _e412 = ex[2u];
        let _e414 = uy[1u];
        let _e417 = ey[2u];
        let _e419 = ux[1u];
        let _e423 = ey[2u];
        let _e425 = ux[0u];
        let _e428 = ex[2u];
        let _e430 = uy[0u];
        let _e434 = det;
        local_12 = (vec2<f32>(((_e412 * _e414) - (_e417 * _e419)), ((_e423 * _e425) - (_e428 * _e430))) / vec2(_e434));
    } else {
        local_12 = vec2<f32>(0f, 0f);
    }
    let _e437 = local_12;
    slope = _e437;
    let _e438 = radius;
    let _e440 = texel_1;
    let _e442 = size_5;
    let _e444 = (*i_4);
    let _e447 = unnamed_1.cascadeDepths[_e444];
    limit_2 = ((((4f * _e438) * _e440) * _e442) / _e447);
    let _e450 = c_8[2u];
    let _e451 = texel_1;
    let _e453 = (*i_4);
    let _e456 = unnamed_1.cascadeDepths[_e453];
    let _e459 = slope;
    let _e461 = size_5;
    let _e463 = limit_2;
    z_1 = ((_e450 - ((0.6f * _e451) / _e456)) - min((length(_e459) / _e461), _e463));
    let _e466 = size_5;
    lo_4 = vec2((0.5f / _e466));
    let _e469 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e469);
    v_5 = 0f;
    let _e471 = radius;
    offset_1 = (vec2<f32>(-0.326f, -0.406f) * _e471);
    let _e473 = uv_7;
    let _e474 = offset_1;
    let _e476 = lo_4;
    let _e477 = hi_4;
    q_4 = clamp((_e473 + _e474), _e476, _e477);
    let _e479 = z_1;
    let _e480 = slope;
    let _e481 = offset_1;
    let _e483 = limit_2;
    let _e485 = limit_2;
    plane_1 = (_e479 + clamp(dot(_e480, _e481), -(_e483), _e485));
    let _e488 = plane_1;
    let _e489 = (*i_4);
    let _e492 = q_4[0u];
    let _e494 = count_1;
    let _e497 = q_4[1u];
    let _e499 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e489) + _e492) / _e494), _e497), 0f);
    let _e502 = v_5;
    v_5 = (_e502 + step(_e488, _e499.x));
    let _e504 = radius;
    offset_2 = (vec2<f32>(-0.84f, -0.074f) * _e504);
    let _e506 = uv_7;
    let _e507 = offset_2;
    let _e509 = lo_4;
    let _e510 = hi_4;
    q_5 = clamp((_e506 + _e507), _e509, _e510);
    let _e512 = z_1;
    let _e513 = slope;
    let _e514 = offset_2;
    let _e516 = limit_2;
    let _e518 = limit_2;
    plane_2 = (_e512 + clamp(dot(_e513, _e514), -(_e516), _e518));
    let _e521 = plane_2;
    let _e522 = (*i_4);
    let _e525 = q_5[0u];
    let _e527 = count_1;
    let _e530 = q_5[1u];
    let _e532 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e522) + _e525) / _e527), _e530), 0f);
    let _e535 = v_5;
    v_5 = (_e535 + step(_e521, _e532.x));
    let _e537 = radius;
    offset_3 = (vec2<f32>(-0.696f, 0.457f) * _e537);
    let _e539 = uv_7;
    let _e540 = offset_3;
    let _e542 = lo_4;
    let _e543 = hi_4;
    q_6 = clamp((_e539 + _e540), _e542, _e543);
    let _e545 = z_1;
    let _e546 = slope;
    let _e547 = offset_3;
    let _e549 = limit_2;
    let _e551 = limit_2;
    plane_3 = (_e545 + clamp(dot(_e546, _e547), -(_e549), _e551));
    let _e554 = plane_3;
    let _e555 = (*i_4);
    let _e558 = q_6[0u];
    let _e560 = count_1;
    let _e563 = q_6[1u];
    let _e565 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e555) + _e558) / _e560), _e563), 0f);
    let _e568 = v_5;
    v_5 = (_e568 + step(_e554, _e565.x));
    let _e570 = radius;
    offset_4 = (vec2<f32>(-0.203f, 0.621f) * _e570);
    let _e572 = uv_7;
    let _e573 = offset_4;
    let _e575 = lo_4;
    let _e576 = hi_4;
    q_7 = clamp((_e572 + _e573), _e575, _e576);
    let _e578 = z_1;
    let _e579 = slope;
    let _e580 = offset_4;
    let _e582 = limit_2;
    let _e584 = limit_2;
    plane_4 = (_e578 + clamp(dot(_e579, _e580), -(_e582), _e584));
    let _e587 = plane_4;
    let _e588 = (*i_4);
    let _e591 = q_7[0u];
    let _e593 = count_1;
    let _e596 = q_7[1u];
    let _e598 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e588) + _e591) / _e593), _e596), 0f);
    let _e601 = v_5;
    v_5 = (_e601 + step(_e587, _e598.x));
    let _e603 = radius;
    offset_5 = (vec2<f32>(0.962f, -0.195f) * _e603);
    let _e605 = uv_7;
    let _e606 = offset_5;
    let _e608 = lo_4;
    let _e609 = hi_4;
    q_8 = clamp((_e605 + _e606), _e608, _e609);
    let _e611 = z_1;
    let _e612 = slope;
    let _e613 = offset_5;
    let _e615 = limit_2;
    let _e617 = limit_2;
    plane_5 = (_e611 + clamp(dot(_e612, _e613), -(_e615), _e617));
    let _e620 = plane_5;
    let _e621 = (*i_4);
    let _e624 = q_8[0u];
    let _e626 = count_1;
    let _e629 = q_8[1u];
    let _e631 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e621) + _e624) / _e626), _e629), 0f);
    let _e634 = v_5;
    v_5 = (_e634 + step(_e620, _e631.x));
    let _e636 = radius;
    offset_6 = (vec2<f32>(0.473f, -0.48f) * _e636);
    let _e638 = uv_7;
    let _e639 = offset_6;
    let _e641 = lo_4;
    let _e642 = hi_4;
    q_9 = clamp((_e638 + _e639), _e641, _e642);
    let _e644 = z_1;
    let _e645 = slope;
    let _e646 = offset_6;
    let _e648 = limit_2;
    let _e650 = limit_2;
    plane_6 = (_e644 + clamp(dot(_e645, _e646), -(_e648), _e650));
    let _e653 = plane_6;
    let _e654 = (*i_4);
    let _e657 = q_9[0u];
    let _e659 = count_1;
    let _e662 = q_9[1u];
    let _e664 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e654) + _e657) / _e659), _e662), 0f);
    let _e667 = v_5;
    v_5 = (_e667 + step(_e653, _e664.x));
    let _e669 = radius;
    offset_7 = (vec2<f32>(0.519f, 0.767f) * _e669);
    let _e671 = uv_7;
    let _e672 = offset_7;
    let _e674 = lo_4;
    let _e675 = hi_4;
    q_10 = clamp((_e671 + _e672), _e674, _e675);
    let _e677 = z_1;
    let _e678 = slope;
    let _e679 = offset_7;
    let _e681 = limit_2;
    let _e683 = limit_2;
    plane_7 = (_e677 + clamp(dot(_e678, _e679), -(_e681), _e683));
    let _e686 = plane_7;
    let _e687 = (*i_4);
    let _e690 = q_10[0u];
    let _e692 = count_1;
    let _e695 = q_10[1u];
    let _e697 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e687) + _e690) / _e692), _e695), 0f);
    let _e700 = v_5;
    v_5 = (_e700 + step(_e686, _e697.x));
    let _e702 = radius;
    offset_8 = (vec2<f32>(0.185f, -0.893f) * _e702);
    let _e704 = uv_7;
    let _e705 = offset_8;
    let _e707 = lo_4;
    let _e708 = hi_4;
    q_11 = clamp((_e704 + _e705), _e707, _e708);
    let _e710 = z_1;
    let _e711 = slope;
    let _e712 = offset_8;
    let _e714 = limit_2;
    let _e716 = limit_2;
    plane_8 = (_e710 + clamp(dot(_e711, _e712), -(_e714), _e716));
    let _e719 = plane_8;
    let _e720 = (*i_4);
    let _e723 = q_11[0u];
    let _e725 = count_1;
    let _e728 = q_11[1u];
    let _e730 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e720) + _e723) / _e725), _e728), 0f);
    let _e733 = v_5;
    v_5 = (_e733 + step(_e719, _e730.x));
    let _e735 = radius;
    offset_9 = (vec2<f32>(0.507f, 0.064f) * _e735);
    let _e737 = uv_7;
    let _e738 = offset_9;
    let _e740 = lo_4;
    let _e741 = hi_4;
    q_12 = clamp((_e737 + _e738), _e740, _e741);
    let _e743 = z_1;
    let _e744 = slope;
    let _e745 = offset_9;
    let _e747 = limit_2;
    let _e749 = limit_2;
    plane_9 = (_e743 + clamp(dot(_e744, _e745), -(_e747), _e749));
    let _e752 = plane_9;
    let _e753 = (*i_4);
    let _e756 = q_12[0u];
    let _e758 = count_1;
    let _e761 = q_12[1u];
    let _e763 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e753) + _e756) / _e758), _e761), 0f);
    let _e766 = v_5;
    v_5 = (_e766 + step(_e752, _e763.x));
    let _e768 = radius;
    offset_10 = (vec2<f32>(0.896f, 0.412f) * _e768);
    let _e770 = uv_7;
    let _e771 = offset_10;
    let _e773 = lo_4;
    let _e774 = hi_4;
    q_13 = clamp((_e770 + _e771), _e773, _e774);
    let _e776 = z_1;
    let _e777 = slope;
    let _e778 = offset_10;
    let _e780 = limit_2;
    let _e782 = limit_2;
    plane_10 = (_e776 + clamp(dot(_e777, _e778), -(_e780), _e782));
    let _e785 = plane_10;
    let _e786 = (*i_4);
    let _e789 = q_13[0u];
    let _e791 = count_1;
    let _e794 = q_13[1u];
    let _e796 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e786) + _e789) / _e791), _e794), 0f);
    let _e799 = v_5;
    v_5 = (_e799 + step(_e785, _e796.x));
    let _e801 = radius;
    offset_11 = (vec2<f32>(-0.322f, -0.933f) * _e801);
    let _e803 = uv_7;
    let _e804 = offset_11;
    let _e806 = lo_4;
    let _e807 = hi_4;
    q_14 = clamp((_e803 + _e804), _e806, _e807);
    let _e809 = z_1;
    let _e810 = slope;
    let _e811 = offset_11;
    let _e813 = limit_2;
    let _e815 = limit_2;
    plane_11 = (_e809 + clamp(dot(_e810, _e811), -(_e813), _e815));
    let _e818 = plane_11;
    let _e819 = (*i_4);
    let _e822 = q_14[0u];
    let _e824 = count_1;
    let _e827 = q_14[1u];
    let _e829 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e819) + _e822) / _e824), _e827), 0f);
    let _e832 = v_5;
    v_5 = (_e832 + step(_e818, _e829.x));
    let _e834 = radius;
    offset_12 = (vec2<f32>(-0.792f, -0.598f) * _e834);
    let _e836 = uv_7;
    let _e837 = offset_12;
    let _e839 = lo_4;
    let _e840 = hi_4;
    q_15 = clamp((_e836 + _e837), _e839, _e840);
    let _e842 = z_1;
    let _e843 = slope;
    let _e844 = offset_12;
    let _e846 = limit_2;
    let _e848 = limit_2;
    plane_12 = (_e842 + clamp(dot(_e843, _e844), -(_e846), _e848));
    let _e851 = plane_12;
    let _e852 = (*i_4);
    let _e855 = q_15[0u];
    let _e857 = count_1;
    let _e860 = q_15[1u];
    let _e862 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e852) + _e855) / _e857), _e860), 0f);
    let _e865 = v_5;
    v_5 = (_e865 + step(_e851, _e862.x));
    let _e867 = v_5;
    return (_e867 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_6: ptr<function, vec3<f32>>, n_8: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>) -> f32 {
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
    var local_13: f32;
    var local_14: f32;
    var param_60: i32;
    var param_61: vec3<f32>;
    var param_62: vec3<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;

    let _e285 = (*p_6);
    let _e287 = unnamed.camera;
    let _e291 = unnamed_1.cascadeView;
    depth = dot((_e285 - _e287.xyz), _e291.xyz);
    let _e296 = unnamed_1.cascadeView[3u];
    count_2 = i32(_e296);
    let _e300 = unnamed_1.cascadeSettings[3u];
    previous_1 = _e300;
    i_5 = 0i;
    loop {
        let _e301 = i_5;
        if (_e301 < 4i) {
            let _e303 = i_5;
            let _e304 = count_2;
            if (_e303 >= _e304) {
                break;
            }
            let _e306 = i_5;
            let _e309 = unnamed_1.cascadeSplits[_e306];
            split = _e309;
            let _e310 = depth;
            let _e311 = split;
            if (_e310 <= _e311) {
                let _e313 = i_5;
                param_55 = _e313;
                let _e314 = (*p_6);
                param_56 = _e314;
                let _e315 = (*n_8);
                param_57 = _e315;
                let _e316 = (*dpdx_2);
                param_58 = _e316;
                let _e317 = (*dpdy_2);
                param_59 = _e317;
                let _e318 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_55), (&param_56), (&param_57), (&param_58), (&param_59));
                v_6 = _e318;
                let _e319 = split;
                let _e320 = previous_1;
                let _e324 = unnamed_1.cascadeSettings[0u];
                band = ((_e319 - _e320) * _e324);
                let _e326 = band;
                if (_e326 > 0f) {
                    let _e328 = split;
                    let _e329 = band;
                    let _e331 = split;
                    let _e332 = depth;
                    local_13 = smoothstep((_e328 - _e329), _e331, _e332);
                } else {
                    local_13 = 0f;
                }
                let _e334 = local_13;
                f_4 = _e334;
                let _e335 = f_4;
                if (_e335 > 0f) {
                    let _e337 = v_6;
                    let _e338 = i_5;
                    let _e340 = count_2;
                    if ((_e338 + 1i) < _e340) {
                        let _e342 = i_5;
                        param_60 = (_e342 + 1i);
                        let _e344 = (*p_6);
                        param_61 = _e344;
                        let _e345 = (*n_8);
                        param_62 = _e345;
                        let _e346 = (*dpdx_2);
                        param_63 = _e346;
                        let _e347 = (*dpdy_2);
                        param_64 = _e347;
                        let _e348 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_60), (&param_61), (&param_62), (&param_63), (&param_64));
                        local_14 = _e348;
                    } else {
                        local_14 = 1f;
                    }
                    let _e349 = local_14;
                    let _e350 = f_4;
                    v_6 = mix(_e337, _e349, _e350);
                }
                let _e352 = v_6;
                return _e352;
            }
            let _e353 = split;
            previous_1 = _e353;
            continue;
        } else {
            break;
        }
        continuing {
            let _e354 = i_5;
            i_5 = (_e354 + 1i);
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
    var phi_469_: bool;
    var phi_476_: bool;

    let _e269 = (*p_7);
    let _e271 = (*p_7);
    edge_2 = min(_e269.xy, (vec2(1f) - _e271.xy));
    let _e277 = edge_2[0u];
    let _e279 = edge_2[1u];
    fade = smoothstep(0f, 0.065f, min(_e277, _e279));
    let _e282 = fade;
    let _e283 = (_e282 == 0f);
    phi_469_ = _e283;
    if !(_e283) {
        let _e286 = (*p_7)[2u];
        phi_469_ = (_e286 < 0f);
    }
    let _e289 = phi_469_;
    phi_476_ = _e289;
    if !(_e289) {
        let _e292 = (*p_7)[2u];
        phi_476_ = (_e292 > 1f);
    }
    let _e295 = phi_476_;
    if _e295 {
        return 1f;
    }
    let _e296 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e296)));
    let _e302 = (*p_7)[2u];
    z_2 = (_e302 - 0.00024f);
    let _e304 = z_2;
    let _e305 = (*p_7);
    let _e307 = textureSample(shadowMapTexture, shadowMapSampler, _e305.xy);
    v_7 = step(_e304, _e307.x);
    let _e310 = d_7;
    a_2 = (_e310 * vec2<f32>(0.53f, 1.23f));
    let _e312 = d_7;
    b_1 = (_e312 * vec2<f32>(1.23f, -0.53f));
    let _e314 = z_2;
    let _e315 = (*p_7);
    let _e317 = a_2;
    let _e319 = textureSample(shadowMapTexture, shadowMapSampler, (_e315.xy + _e317));
    let _e322 = z_2;
    let _e323 = (*p_7);
    let _e325 = a_2;
    let _e327 = textureSample(shadowMapTexture, shadowMapSampler, (_e323.xy - _e325));
    let _e331 = v_7;
    v_7 = (_e331 + (step(_e314, _e319.x) + step(_e322, _e327.x)));
    let _e333 = z_2;
    let _e334 = (*p_7);
    let _e336 = b_1;
    let _e338 = textureSample(shadowMapTexture, shadowMapSampler, (_e334.xy + _e336));
    let _e341 = z_2;
    let _e342 = (*p_7);
    let _e344 = b_1;
    let _e346 = textureSample(shadowMapTexture, shadowMapSampler, (_e342.xy - _e344));
    let _e350 = v_7;
    v_7 = (_e350 + (step(_e333, _e338.x) + step(_e341, _e346.x)));
    let _e352 = v_7;
    let _e354 = fade;
    return mix(1f, (_e352 * 0.2f), _e354);
}

fn hash21_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    var a_3: vec3<f32>;

    let _e263 = (*p_8);
    a_3 = fract((_e263.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e267 = a_3;
    let _e268 = a_3;
    let _e273 = a_3;
    a_3 = (_e273 + vec3(dot(_e267, (_e268.yzx + vec3(33.33f)))));
    let _e277 = a_3[0u];
    let _e279 = a_3[1u];
    let _e282 = a_3[2u];
    return fract(((_e277 + _e279) * _e282));
}

fn noise2_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var q_16: vec2<f32>;
    var f_5: vec2<f32>;
    var param_65: vec2<f32>;
    var param_66: vec2<f32>;
    var param_67: vec2<f32>;
    var param_68: vec2<f32>;

    let _e268 = (*p_9);
    q_16 = floor(_e268);
    let _e270 = (*p_9);
    f_5 = fract(_e270);
    let _e272 = f_5;
    let _e273 = f_5;
    let _e275 = f_5;
    f_5 = ((_e272 * _e273) * (vec2(3f) - (_e275 * 2f)));
    let _e280 = q_16;
    param_65 = _e280;
    let _e281 = hash21_u0028_vf2_u003b((&param_65));
    let _e282 = q_16;
    param_66 = (_e282 + vec2<f32>(1f, 0f));
    let _e284 = hash21_u0028_vf2_u003b((&param_66));
    let _e286 = f_5[0u];
    let _e288 = q_16;
    param_67 = (_e288 + vec2<f32>(0f, 1f));
    let _e290 = hash21_u0028_vf2_u003b((&param_67));
    let _e291 = q_16;
    param_68 = (_e291 + vec2<f32>(1f, 1f));
    let _e293 = hash21_u0028_vf2_u003b((&param_68));
    let _e295 = f_5[0u];
    let _e298 = f_5[1u];
    return mix(mix(_e281, _e284, _e286), mix(_e290, _e293, _e295), _e298);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_10: vec2<f32>;
    var n_9: f32;
    var param_69: vec2<f32>;
    var param_70: vec2<f32>;
    var param_71: vec2<f32>;

    let _e270 = (*xz);
    let _e271 = (*motion);
    let _e273 = (*time);
    let _e277 = (*motion)[2u];
    p_10 = ((_e270 - (_e271.xy * _e273)) / vec2(_e277));
    let _e280 = p_10;
    param_69 = _e280;
    let _e281 = noise2_u0028_vf2_u003b((&param_69));
    let _e283 = p_10;
    param_70 = ((_e283 * 2.03f) + vec2(7.1f));
    let _e287 = noise2_u0028_vf2_u003b((&param_70));
    let _e290 = p_10;
    param_71 = ((_e290 * 4.11f) + vec2(2.3f));
    let _e294 = noise2_u0028_vf2_u003b((&param_71));
    n_9 = (((0.5f * _e281) + (0.3f * _e287)) + (0.2f * _e294));
    let _e298 = (*layer_2)[2u];
    let _e302 = (*layer_2)[2u];
    let _e305 = n_9;
    return smoothstep(((1f - _e298) - 0.12f), ((1f - _e302) + 0.12f), _e305);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_11: ptr<function, vec3<f32>>, l_3: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_3: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_3: f32;
    var depth_1: f32;
    var param_72: vec2<f32>;
    var param_73: f32;
    var param_74: vec4<f32>;
    var param_75: vec4<f32>;
    var phi_1887_: bool;
    var phi_1894_: bool;
    var phi_1901_: bool;

    phi_1887_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e274 = (*layer_3)[1u];
        phi_1887_ = (_e274 <= 0f);
    }
    let _e277 = phi_1887_;
    phi_1894_ = _e277;
    if !(_e277) {
        let _e280 = (*motion_1)[3u];
        phi_1894_ = (_e280 <= 0f);
    }
    let _e283 = phi_1894_;
    phi_1901_ = _e283;
    if !(_e283) {
        let _e286 = (*l_3)[1u];
        phi_1901_ = (_e286 <= 0.01f);
    }
    let _e289 = phi_1901_;
    if _e289 {
        return 1f;
    }
    let _e291 = (*layer_3)[0u];
    let _e293 = (*layer_3)[1u];
    let _e297 = (*p_11)[1u];
    let _e300 = (*l_3)[1u];
    t_3 = (((_e291 + (0.5f * _e293)) - _e297) / _e300);
    let _e302 = t_3;
    if (_e302 <= 0f) {
        return 1f;
    }
    let _e304 = (*p_11);
    let _e306 = (*l_3);
    let _e308 = t_3;
    param_72 = (_e304.xz + (_e306.xz * _e308));
    let _e311 = (*time_1);
    param_73 = _e311;
    let _e312 = (*layer_3);
    param_74 = _e312;
    let _e313 = (*motion_1);
    param_75 = _e313;
    let _e314 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_72), (&param_73), (&param_74), (&param_75));
    let _e316 = (*layer_3)[3u];
    let _e319 = (*layer_3)[1u];
    let _e323 = (*l_3)[1u];
    depth_1 = ((((_e314 * _e316) * _e319) * 0.6f) / _e323);
    let _e325 = depth_1;
    let _e329 = (*motion_1)[3u];
    return mix(1f, exp(-(_e325)), _e329);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(n_10: ptr<function, vec3<f32>>, dpdx_3: ptr<function, vec3<f32>>, dpdy_3: ptr<function, vec3<f32>>, depthSlope_1: ptr<function, vec2<f32>>) -> f32 {
    var clouds: f32;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: f32;
    var param_79: vec4<f32>;
    var param_80: vec4<f32>;
    var param_81: vec3<f32>;
    var l_4: vec3<f32>;
    var b_2: vec3<f32>;
    var local_15: vec3<f32>;
    var param_82: vec3<f32>;
    var param_83: vec3<f32>;
    var param_84: vec3<f32>;
    var param_85: vec3<f32>;
    var param_86: vec3<f32>;
    var param_87: vec3<f32>;
    var param_88: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var param_91: vec2<f32>;
    var phi_1984_: bool;

    let _e286 = unnamed.sun;
    let _e289 = world_1;
    param_76 = _e289;
    param_77 = normalize(_e286.xyz);
    let _e292 = unnamed.camera[3u];
    param_78 = _e292;
    let _e294 = unnamed_1.cloudLayer;
    param_79 = _e294;
    let _e296 = unnamed_1.cloudMotion;
    param_80 = _e296;
    let _e297 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_76), (&param_77), (&param_78), (&param_79), (&param_80));
    clouds = _e297;
    phi_1984_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e301 = unnamed_1.cascadeView[3u];
        phi_1984_ = (_e301 < 0.5f);
    }
    let _e304 = phi_1984_;
    if _e304 {
        let _e305 = shadowCoord_1;
        param_81 = _e305;
        let _e306 = visibility_u0028_vf3_u003b((&param_81));
        let _e307 = clouds;
        return (_e306 * _e307);
    }
    let _e310 = unnamed.sun;
    l_4 = normalize(_e310.xyz);
    let _e313 = (*n_10);
    let _e314 = l_4;
    if (dot(_e313, _e314) < 0f) {
        let _e317 = (*n_10);
        local_15 = -(_e317);
    } else {
        let _e319 = (*n_10);
        local_15 = _e319;
    }
    let _e320 = local_15;
    b_2 = _e320;
    let _e321 = world_1;
    param_82 = _e321;
    let _e322 = b_2;
    param_83 = _e322;
    let _e323 = (*dpdx_3);
    param_84 = _e323;
    let _e324 = (*dpdy_3);
    param_85 = _e324;
    let _e325 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_82), (&param_83), (&param_84), (&param_85));
    let _e326 = world_1;
    param_86 = _e326;
    let _e327 = b_2;
    param_87 = _e327;
    let _e328 = l_4;
    param_88 = _e328;
    let _e329 = (*dpdx_3);
    param_89 = _e329;
    let _e330 = (*dpdy_3);
    param_90 = _e330;
    let _e331 = (*depthSlope_1);
    param_91 = _e331;
    let _e332 = contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_86), (&param_87), (&param_88), (&param_89), (&param_90), (&param_91));
    let _e334 = clouds;
    return ((_e325 * _e332) * _e334);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_4: i32;
    var p_12: vec2<f32>;
    var cell: vec2<f32>;
    var seed: f32;
    var param_92: vec2<f32>;
    var center_2: vec2<f32>;
    var param_93: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_16: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_4 = 0i;
    loop {
        let _e277 = layer_4;
        if (_e277 < 2i) {
            let _e279 = (*xz_1);
            let _e281 = layer_4;
            let _e284 = layer_4;
            p_12 = ((_e279 * 3.1f) + vec2<f32>((f32(_e281) * 17.3f), (f32(_e284) * 7.9f)));
            let _e289 = p_12;
            cell = floor(_e289);
            let _e291 = cell;
            let _e292 = layer_4;
            param_92 = (_e291 + vec2((f32(_e292) * 31f)));
            let _e297 = hash21_u0028_vf2_u003b((&param_92));
            seed = _e297;
            let _e298 = cell;
            let _e301 = seed;
            let _e302 = cell;
            param_93 = (_e302 + vec2(5.7f));
            let _e305 = hash21_u0028_vf2_u003b((&param_93));
            center_2 = ((_e298 + vec2(0.25f)) + (vec2<f32>(_e301, _e305) * 0.5f));
            let _e309 = (*time_2);
            let _e311 = seed;
            age = fract(((_e309 * 1.1f) + (_e311 * 7.3f)));
            let _e315 = p_12;
            let _e316 = center_2;
            d_8 = (_e315 - _e316);
            let _e318 = d_8;
            r_3 = length(_e318);
            let _e320 = r_3;
            let _e321 = age;
            ring = (_e320 - (_e321 * 0.45f));
            let _e324 = ring;
            let _e327 = ring;
            let _e329 = ring;
            let _e334 = age;
            wave = ((sin((_e324 * 42f)) * exp(((-(_e327) * _e329) * 160f))) * (1f - _e334));
            let _e337 = r_3;
            if (_e337 > 0.0001f) {
                let _e339 = d_8;
                let _e340 = r_3;
                let _e343 = wave;
                local_16 = ((_e339 / vec2(_e340)) * _e343);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e345 = local_16;
            let _e346 = slope_1;
            slope_1 = (_e346 + _e345);
            continue;
        } else {
            break;
        }
        continuing {
            let _e348 = layer_4;
            layer_4 = (_e348 + 1i);
        }
    }
    let _e350 = slope_1;
    return (_e350 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_6: ptr<function, f32>, ao_2: ptr<function, f32>, n_11: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var cover_1: f32;
    var param_94: vec3<f32>;
    var wet: f32;
    var snow: f32;
    var puddles: f32;
    var rain: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_95: vec2<f32>;
    var param_96: vec2<f32>;
    var param_97: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_17: vec2<f32>;
    var param_98: vec2<f32>;
    var param_99: f32;
    var lying: f32;
    var param_100: vec2<f32>;

    let _e287 = world_1;
    param_94 = _e287;
    let _e288 = shelterCover_u0028_vf3_u003b((&param_94));
    cover_1 = _e288;
    let _e292 = unnamed_1.weatherData[0i][0u];
    let _e296 = unnamed_1.weatherData[1i][0u];
    let _e297 = cover_1;
    wet = mix(_e292, _e296, _e297);
    let _e302 = unnamed_1.weatherData[0i][2u];
    let _e306 = unnamed_1.weatherData[1i][1u];
    let _e307 = cover_1;
    snow = mix(_e302, _e306, _e307);
    let _e312 = unnamed_1.weatherData[0i][1u];
    let _e313 = cover_1;
    puddles = (_e312 * (1f - _e313));
    let _e319 = unnamed_1.weatherData[0i][3u];
    let _e320 = cover_1;
    rain = (_e319 * (1f - _e320));
    let _e324 = (*geometric)[1u];
    up = clamp(_e324, 0f, 1f);
    let _e326 = world_1;
    let _e331 = unnamed_1.weatherData[2i][3u];
    xz_2 = (_e326.xz / vec2(max(_e331, 0.001f)));
    let _e335 = xz_2;
    param_95 = _e335;
    let _e336 = noise2_u0028_vf2_u003b((&param_95));
    let _e338 = xz_2;
    param_96 = ((_e338 * 2.7f) + vec2(3.1f));
    let _e342 = noise2_u0028_vf2_u003b((&param_96));
    let _e345 = xz_2;
    param_97 = ((_e345 * 7.3f) + vec2(1.7f));
    let _e349 = noise2_u0028_vf2_u003b((&param_97));
    pattern = (((0.62f * _e336) + (0.26f * _e342)) + (0.12f * _e349));
    let _e352 = wet;
    if (_e352 > 0f) {
        let _e354 = wet;
        let _e355 = up;
        let _e359 = pattern;
        w_1 = ((_e354 * (0.45f + (0.55f * _e355))) * (0.85f + (0.3f * _e359)));
        let _e363 = w_1;
        w_1 = clamp(_e363, 0f, 1f);
        let _e365 = w_1;
        let _e367 = (*metallic_3);
        let _e371 = (*base_4);
        (*base_4) = (_e371 * (1f - ((0.5f * _e365) * (1f - _e367))));
        let _e373 = (*roughness_6);
        let _e374 = (*roughness_6);
        let _e376 = w_1;
        (*roughness_6) = mix(_e373, min(_e374, 0.12f), _e376);
    }
    let _e378 = puddles;
    let _e380 = up;
    if ((_e378 > 0f) && (_e380 > 0.9f)) {
        let _e383 = puddles;
        let _e386 = puddles;
        let _e389 = pattern;
        let _e392 = up;
        water = (smoothstep(((1f - _e383) - 0.04f), ((1f - _e386) + 0.04f), (1f - _e389)) * smoothstep(0.9f, 0.97f, _e392));
        let _e395 = water;
        let _e397 = (*metallic_3);
        let _e401 = (*base_4);
        (*base_4) = (_e401 * (1f - ((0.35f * _e395) * (1f - _e397))));
        let _e403 = (*metallic_3);
        let _e404 = water;
        (*metallic_3) = mix(_e403, 0f, _e404);
        let _e406 = (*roughness_6);
        let _e407 = water;
        (*roughness_6) = mix(_e406, 0.02f, _e407);
        let _e409 = (*ao_2);
        let _e410 = water;
        (*ao_2) = mix(_e409, 1f, _e410);
        let _e412 = rain;
        if (_e412 > 0f) {
            let _e414 = rain;
            let _e415 = world_1;
            param_98 = _e415.xz;
            let _e419 = unnamed.camera[3u];
            param_99 = _e419;
            let _e420 = ripples_u0028_vf2_u003b_f1_u003b((&param_98), (&param_99));
            local_17 = (_e420 * _e414);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e422 = local_17;
        slope_2 = _e422;
        let _e423 = (*n_11);
        let _e425 = slope_2[0u];
        let _e428 = slope_2[1u];
        let _e432 = water;
        (*n_11) = normalize(mix(_e423, normalize(vec3<f32>(-(_e425), 1f, -(_e428))), vec3(_e432)));
    }
    let _e436 = snow;
    if (_e436 > 0f) {
        let _e438 = up;
        let _e440 = snow;
        let _e443 = snow;
        let _e446 = pattern;
        let _e449 = world_1;
        param_100 = (_e449.xz * 9.1f);
        let _e452 = noise2_u0028_vf2_u003b((&param_100));
        lying = (smoothstep(0.35f, 0.8f, _e438) * smoothstep(((1f - _e440) - 0.1f), ((1f - _e443) + 0.1f), ((1f - (0.5f * _e446)) - (0.5f * _e452))));
        let _e457 = (*base_4);
        let _e458 = lying;
        (*base_4) = mix(_e457, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e458));
        let _e461 = (*metallic_3);
        let _e462 = lying;
        (*metallic_3) = mix(_e461, 0f, _e462);
        let _e464 = (*roughness_6);
        let _e465 = lying;
        (*roughness_6) = mix(_e464, 0.7f, _e465);
        let _e467 = (*ao_2);
        let _e468 = lying;
        (*ao_2) = mix(_e467, 1f, _e468);
        let _e470 = (*n_11);
        let _e471 = (*geometric);
        let _e472 = lying;
        (*n_11) = normalize(mix(_e470, _e471, vec3(_e472)));
    }
    return;
}

fn backFace_u0028_() -> bool {
    let _e261 = gl_FrontFacing_1;
    let _e263 = mapRegion_1[3u];
    return (_e261 == ((i32(_e263) & 8i) != 0i));
}

fn mapUV_u0028_i1_u003b(bit: ptr<function, i32>) -> vec2<f32> {
    var local_18: vec2<f32>;

    let _e264 = mapRegion_1[1u];
    let _e266 = (*bit);
    if ((i32(_e264) & _e266) != 0i) {
        let _e269 = coord_1;
        local_18 = _e269.zw;
    } else {
        let _e271 = coord_1;
        local_18 = _e271.xy;
    }
    let _e273 = local_18;
    return _e273;
}

fn hasMap_u0028_i1_u003b(bit_1: ptr<function, i32>) -> bool {
    let _e263 = mapRegion_1[0u];
    let _e265 = (*bit_1);
    return ((i32(_e263) & _e265) != 0i);
}

fn mappedBase_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var param_101: i32;
    var param_102: i32;
    var flags: i32;
    var mode: i32;
    var phi_341_: bool;
    var phi_355_: bool;

    let _e267 = unnamed.baseFactor;
    let _e268 = albedo_1;
    base_5 = (_e267 * _e268);
    param_101 = 1i;
    let _e270 = hasMap_u0028_i1_u003b((&param_101));
    if _e270 {
        param_102 = 1i;
        let _e271 = mapUV_u0028_i1_u003b((&param_102));
        let _e272 = textureSample(baseMapTexture, baseMapSampler, _e271);
        let _e273 = base_5;
        base_5 = (_e273 * _e272);
    }
    let _e276 = mapRegion_1[3u];
    flags = i32(_e276);
    let _e278 = flags;
    mode = (_e278 & 3i);
    let _e280 = flags;
    let _e282 = ((_e280 & 4i) == 0i);
    phi_341_ = _e282;
    if _e282 {
        let _e283 = backFace_u0028_();
        phi_341_ = _e283;
    }
    let _e285 = phi_341_;
    if _e285 {
        discard;
    }
    let _e286 = mode;
    let _e287 = (_e286 == 1i);
    phi_355_ = _e287;
    if _e287 {
        let _e289 = base_5[3u];
        let _e291 = mapRegion_1[2u];
        phi_355_ = (_e289 < _e291);
    }
    let _e294 = phi_355_;
    if _e294 {
        discard;
    }
    let _e295 = mode;
    if (_e295 != 2i) {
        base_5[3u] = 1f;
    }
    let _e298 = base_5;
    return _e298;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_12: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var normalUV: vec2<f32>;
    var param_103: i32;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_19: vec3<f32>;
    var param_104: vec3<f32>;
    var param_105: vec3<f32>;

    let _e278 = world_1;
    let _e279 = dpdx(_e278);
    dx = _e279;
    let _e280 = world_1;
    let _e281 = dpdy(_e280);
    dy = _e281;
    param_103 = 2i;
    let _e282 = mapUV_u0028_i1_u003b((&param_103));
    normalUV = _e282;
    let _e283 = normalUV;
    let _e284 = dpdx(_e283);
    uvX = _e284;
    let _e285 = normalUV;
    let _e286 = dpdy(_e285);
    uvY = _e286;
    let _e288 = uvX[0u];
    let _e290 = uvY[1u];
    let _e293 = uvX[1u];
    let _e295 = uvY[0u];
    det_1 = ((_e288 * _e290) - (_e293 * _e295));
    let _e298 = det_1;
    let _e299 = det_1;
    let _e301 = uvX;
    let _e302 = uvX;
    let _e305 = uvY;
    let _e306 = uvY;
    if ((_e298 * _e299) <= ((0.0000000001f * dot(_e301, _e302)) * dot(_e305, _e306))) {
        let _e310 = (*n_12);
        return _e310;
    }
    let _e311 = dx;
    let _e313 = uvY[1u];
    let _e315 = dy;
    let _e317 = uvX[1u];
    let _e320 = det_1;
    du = (((_e311 * _e313) - (_e315 * _e317)) * sign(_e320));
    let _e323 = dy;
    let _e325 = uvX[0u];
    let _e327 = dx;
    let _e329 = uvY[0u];
    let _e332 = det_1;
    dv = (((_e323 * _e325) - (_e327 * _e329)) * sign(_e332));
    let _e335 = du;
    let _e336 = (*n_12);
    let _e337 = (*n_12);
    let _e338 = du;
    tangent = (_e335 - (_e336 * dot(_e337, _e338)));
    let _e342 = tangent;
    let _e343 = tangent;
    let _e345 = du;
    let _e346 = du;
    if (dot(_e342, _e343) <= (0.0000000001f * dot(_e345, _e346))) {
        let _e350 = (*n_12);
        return _e350;
    }
    let _e351 = tangent;
    tangent = normalize(_e351);
    let _e353 = (*n_12);
    let _e354 = tangent;
    bitangent = cross(_e353, _e354);
    let _e356 = bitangent;
    let _e357 = dv;
    handedness = dot(_e356, _e357);
    let _e359 = handedness;
    let _e360 = handedness;
    let _e362 = dv;
    let _e363 = dv;
    if ((_e359 * _e360) <= (0.0000000001f * dot(_e362, _e363))) {
        let _e367 = (*n_12);
        return _e367;
    }
    let _e368 = (*sampleRGB);
    local_19 = ((_e368 * 2f) - vec3(1f));
    let _e374 = unnamed.emissionNormal[3u];
    let _e375 = local_19;
    let _e377 = (_e375.xy * _e374);
    local_19[0u] = _e377.x;
    local_19[1u] = _e377.y;
    let _e382 = tangent;
    let _e384 = local_19[0u];
    let _e386 = bitangent;
    let _e387 = handedness;
    let _e391 = local_19[1u];
    let _e394 = (*n_12);
    let _e396 = local_19[2u];
    param_104 = (((_e382 * _e384) + ((_e386 * sign(_e387)) * _e391)) + (_e394 * _e396));
    let _e399 = (*n_12);
    param_105 = _e399;
    let _e400 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_104), (&param_105));
    return _e400;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_13: vec3<f32>;
    var param_106: vec3<f32>;
    var param_107: vec3<f32>;
    var dpdx_4: vec3<f32>;
    var dpdy_4: vec3<f32>;
    var depthSlope_2: vec2<f32>;
    var param_108: i32;
    var encoded: vec3<f32>;
    var param_109: i32;
    var xy: vec2<f32>;
    var param_110: vec3<f32>;
    var param_111: vec3<f32>;
    var param_112: i32;
    var param_113: i32;
    var param_114: i32;
    var param_115: i32;
    var param_116: i32;
    var param_117: i32;
    var base_6: vec4<f32>;
    var metallic_4: f32;
    var roughness_7: f32;
    var ao_3: f32;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: vec3<f32>;
    var param_121: f32;
    var param_122: f32;
    var param_123: f32;
    var param_124: vec3<f32>;
    var param_125: vec3<f32>;
    var transmittedFraction: f32;
    var local_20: f32;
    var shadedBase: vec3<f32>;
    var v_8: vec3<f32>;
    var param_126: vec3<f32>;
    var param_127: vec3<f32>;
    var l_5: vec3<f32>;
    var param_128: vec3<f32>;
    var param_129: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_130: vec3<f32>;
    var param_131: vec3<f32>;
    var param_132: vec3<f32>;
    var param_133: vec3<f32>;
    var param_134: vec3<f32>;
    var param_135: vec2<f32>;
    var param_136: vec3<f32>;
    var param_137: f32;
    var param_138: f32;
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var first_1: i32;
    var count_3: i32;
    var clustered: bool;
    var grid_3: vec4<f32>;
    var slices: vec4<f32>;
    var ndc_6: vec2<f32>;
    var tile_1: vec2<i32>;
    var range: f32;
    var slice: i32;
    var local_21: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_142: i32;
    var entry_1: vec2<f32>;
    var local_22: vec2<f32>;
    var k_3: i32;
    var item: i32;
    var i_6: i32;
    var param_143: i32;
    var offset_13: i32;
    var source: vec4<f32>;
    var param_144: i32;
    var intensity_1: vec4<f32>;
    var param_145: i32;
    var delta_1: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var spot_1: bool;
    var cone: vec4<f32>;
    var param_146: i32;
    var settings_1: vec4<f32>;
    var param_147: i32;
    var angle: f32;
    var param_148: i32;
    var param_149: bool;
    var param_150: vec3<f32>;
    var param_151: vec3<f32>;
    var param_152: f32;
    var param_153: f32;
    var param_154: vec3<f32>;
    var param_155: f32;
    var param_156: f32;
    var param_157: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;
    var ambient_1: vec3<f32>;
    var reflection_2: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: f32;
    var param_162: f32;
    var param_163: f32;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var param_166: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: f32;
    var param_169: f32;
    var param_170: vec3<f32>;
    var view_1: i32;
    var param_171: i32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var param_174: f32;
    var param_175: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var param_178: f32;
    var radiance: vec3<f32>;
    var param_179: vec3<f32>;
    var fresnelLoss: f32;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: f32;
    var param_183: vec3<f32>;
    var phi_5052_: bool;
    var phi_5139_: bool;
    var phi_5147_: bool;
    var phi_5153_: bool;

    let _e398 = unnamed.emissionNormal;
    emission = _e398.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e400 = surfaceNormal_1;
    param_106 = _e400;
    param_107 = vec3<f32>(0f, 1f, 0f);
    let _e401 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_106), (&param_107));
    n_13 = _e401;
    let _e402 = world_1;
    let _e403 = dpdx(_e402);
    dpdx_4 = _e403;
    let _e404 = world_1;
    let _e405 = dpdy(_e404);
    dpdy_4 = _e405;
    let _e407 = gl_FragCoord_1[2u];
    let _e408 = dpdx(_e407);
    let _e410 = gl_FragCoord_1[2u];
    let _e411 = dpdy(_e410);
    depthSlope_2 = vec2<f32>(_e408, _e411);
    param_108 = 2i;
    let _e413 = hasMap_u0028_i1_u003b((&param_108));
    if _e413 {
        param_109 = 2i;
        let _e414 = mapUV_u0028_i1_u003b((&param_109));
        let _e415 = textureSample(normalMapTexture, normalMapSampler, _e414);
        encoded = _e415.xyz;
        let _e418 = mapRegion_1[3u];
        if ((i32(_e418) & 16i) != 0i) {
            let _e422 = encoded;
            xy = ((_e422.xy * 2f) - vec2(1f));
            let _e427 = xy;
            let _e428 = xy;
            encoded[2u] = (0.5f + (0.5f * sqrt(max(0f, (1f - dot(_e427, _e428))))));
        }
        let _e436 = n_13;
        param_110 = _e436;
        let _e437 = encoded;
        param_111 = _e437;
        let _e438 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_110), (&param_111));
        n_13 = _e438;
    }
    param_112 = 4i;
    let _e439 = hasMap_u0028_i1_u003b((&param_112));
    if _e439 {
        param_113 = 4i;
        let _e440 = mapUV_u0028_i1_u003b((&param_113));
        let _e441 = textureSample(metalRoughMapTexture, metalRoughMapSampler, _e440);
        let _e442 = _e441.yz;
        orm[1u] = _e442.x;
        orm[2u] = _e442.y;
    }
    param_114 = 8i;
    let _e447 = hasMap_u0028_i1_u003b((&param_114));
    if _e447 {
        param_115 = 8i;
        let _e448 = mapUV_u0028_i1_u003b((&param_115));
        let _e449 = textureSample(occlusionMapTexture, occlusionMapSampler, _e448);
        orm[0u] = _e449.x;
    }
    param_116 = 16i;
    let _e452 = hasMap_u0028_i1_u003b((&param_116));
    if _e452 {
        param_117 = 16i;
        let _e453 = mapUV_u0028_i1_u003b((&param_117));
        let _e454 = textureSample(emissiveMapTexture, emissiveMapSampler, _e453);
        let _e456 = emission;
        emission = (_e456 * _e454.xyz);
    }
    let _e458 = mappedBase_u0028_();
    base_6 = _e458;
    let _e459 = backFace_u0028_();
    if _e459 {
        let _e460 = n_13;
        n_13 = -(_e460);
    }
    let _e463 = metalRoughOcclusion[0u];
    let _e465 = orm[2u];
    metallic_4 = clamp((_e463 * _e465), 0f, 1f);
    let _e469 = metalRoughOcclusion[1u];
    let _e471 = orm[1u];
    roughness_7 = clamp((_e469 * _e471), 0.045f, 1f);
    let _e475 = orm[0u];
    let _e477 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e475, _e477);
    let _e482 = unnamed_1.weatherData[1i][3u];
    let _e483 = (_e482 > 0f);
    phi_5052_ = _e483;
    if !(_e483) {
        let _e487 = unnamed_1.weatherData[0i];
        let _e490 = unnamed_1.weatherData[0i];
        let _e495 = unnamed_1.weatherData[1i][0u];
        let _e500 = unnamed_1.weatherData[1i][1u];
        phi_5052_ = (((dot(_e487, _e490) + _e495) + _e500) > 0f);
    }
    let _e504 = phi_5052_;
    weather = _e504;
    if NO_WEATHER {
        weather = false;
    }
    let _e505 = weather;
    if _e505 {
        let _e506 = base_6;
        b_3 = _e506.xyz;
        let _e508 = surfaceNormal_1;
        param_118 = _e508;
        param_119 = vec3<f32>(0f, 1f, 0f);
        let _e509 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_118), (&param_119));
        let _e510 = b_3;
        param_120 = _e510;
        let _e511 = metallic_4;
        param_121 = _e511;
        let _e512 = roughness_7;
        param_122 = _e512;
        let _e513 = ao_3;
        param_123 = _e513;
        let _e514 = n_13;
        param_124 = _e514;
        param_125 = _e509;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_120), (&param_121), (&param_122), (&param_123), (&param_124), (&param_125));
        let _e515 = param_120;
        b_3 = _e515;
        let _e516 = param_121;
        metallic_4 = _e516;
        let _e517 = param_122;
        roughness_7 = _e517;
        let _e518 = param_123;
        ao_3 = _e518;
        let _e519 = param_124;
        n_13 = _e519;
        let _e520 = b_3;
        base_6[0u] = _e520.x;
        base_6[1u] = _e520.y;
        base_6[2u] = _e520.z;
    }
    let _e530 = unnamed_1.localLights[2i][3u];
    if (_e530 > 0.5f) {
        let _e533 = metalRoughOcclusion[3u];
        let _e535 = metallic_4;
        local_20 = (clamp(_e533, 0f, 1f) * (1f - _e535));
    } else {
        local_20 = 0f;
    }
    let _e538 = local_20;
    transmittedFraction = _e538;
    if NO_TRANSMISSION {
        transmittedFraction = 0f;
    }
    let _e539 = base_6;
    let _e541 = transmittedFraction;
    shadedBase = (_e539.xyz * (1f - _e541));
    let _e545 = unnamed.camera;
    let _e547 = world_1;
    param_126 = (_e545.xyz - _e547);
    let _e549 = n_13;
    param_127 = _e549;
    let _e550 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_126), (&param_127));
    v_8 = _e550;
    let _e552 = unnamed.sun;
    param_128 = _e552.xyz;
    param_129 = vec3<f32>(0f, 0f, 0f);
    let _e554 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_128), (&param_129));
    l_5 = _e554;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5139_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e558 = unnamed_1.cascadeView[3u];
        phi_5139_ = (_e558 < 0.5f);
    }
    let _e561 = phi_5139_;
    phi_5147_ = _e561;
    if !(_e561) {
        let _e563 = n_13;
        let _e564 = l_5;
        phi_5147_ = (dot(_e563, _e564) > 0f);
    }
    let _e568 = phi_5147_;
    phi_5153_ = _e568;
    if !(_e568) {
        let _e570 = debugView_u0028_();
        phi_5153_ = (_e570 == 9i);
    }
    let _e573 = phi_5153_;
    if _e573 {
        let _e574 = surfaceNormal_1;
        param_130 = _e574;
        let _e575 = n_13;
        param_131 = _e575;
        let _e576 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_130), (&param_131));
        param_132 = _e576;
        let _e577 = dpdx_4;
        param_133 = _e577;
        let _e578 = dpdy_4;
        param_134 = _e578;
        let _e579 = depthSlope_2;
        param_135 = _e579;
        let _e580 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b((&param_132), (&param_133), (&param_134), (&param_135));
        shadow_1 = _e580;
        let _e581 = shadow_1;
        if (_e581 > 0f) {
            let _e583 = shadedBase;
            param_136 = _e583;
            let _e584 = metallic_4;
            param_137 = _e584;
            let _e585 = roughness_7;
            param_138 = _e585;
            let _e586 = n_13;
            param_139 = _e586;
            let _e587 = v_8;
            param_140 = _e587;
            let _e588 = l_5;
            param_141 = _e588;
            let _e589 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_136), (&param_137), (&param_138), (&param_139), (&param_140), (&param_141));
            let _e590 = shadow_1;
            direct_1 = (_e589 * _e590);
        }
    }
    first_1 = 0i;
    count_3 = 0i;
    let _e595 = unnamed_1.localLights[0i][0u];
    clustered = (_e595 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e597 = clustered;
    if _e597 {
        let _e600 = unnamed_1.localLights[1i];
        grid_3 = _e600;
        let _e603 = unnamed_1.localLights[2i];
        slices = _e603;
        let _e604 = screenPosition;
        let _e607 = screenPosition[2u];
        ndc_6 = (_e604.xy / vec2(_e607));
        let _e610 = ndc_6;
        let _e614 = grid_3;
        let _e618 = grid_3;
        tile_1 = vec2<i32>(clamp(floor((((_e610 * 0.5f) + vec2(0.5f)) * _e614.xy)), vec2<f32>(0f, 0f), (_e618.xy - vec2(1f))));
        let _e624 = world_1;
        let _e626 = unnamed.camera;
        range = length((_e624 - _e626.xyz));
        let _e630 = range;
        let _e632 = slices[0u];
        if (_e630 <= _e632) {
            local_21 = 0i;
        } else {
            let _e634 = range;
            let _e636 = slices[0u];
            let _e640 = slices[1u];
            local_21 = i32(floor((log((_e634 / _e636)) * _e640)));
        }
        let _e644 = local_21;
        slice = _e644;
        let _e645 = slice;
        let _e647 = grid_3[2u];
        if (_e645 < i32(_e647)) {
            let _e650 = slice;
            let _e652 = grid_3[1u];
            let _e656 = tile_1[1u];
            let _e659 = grid_3[0u];
            let _e663 = tile_1[0u];
            cluster = ((((_e650 * i32(_e652)) + _e656) * i32(_e659)) + _e663);
            let _e666 = grid_3[3u];
            let _e668 = cluster;
            param_142 = (i32(_e666) + (_e668 / 2i));
            let _e671 = lightTexel_u0028_i1_u003b((&param_142));
            ranges = _e671;
            let _e672 = cluster;
            if ((_e672 & 1i) == 0i) {
                let _e675 = ranges;
                local_22 = _e675.xy;
            } else {
                let _e677 = ranges;
                local_22 = _e677.zw;
            }
            let _e679 = local_22;
            entry_1 = _e679;
            let _e681 = entry_1[0u];
            first_1 = i32(_e681);
            let _e684 = entry_1[1u];
            count_3 = i32(_e684);
        }
    }
    k_3 = 0i;
    loop {
        let _e686 = k_3;
        let _e687 = count_3;
        if (_e686 < _e687) {
            let _e689 = first_1;
            let _e690 = k_3;
            item = (_e689 + _e690);
            let _e695 = unnamed_1.localLights[2i][2u];
            let _e697 = item;
            param_143 = (i32(_e695) + (_e697 / 4i));
            let _e700 = lightTexel_u0028_i1_u003b((&param_143));
            let _e701 = item;
            let _e702 = (_e701 & 3i);
            i_6 = i32(select(select(select(_e700[0i], _e700[1i], (1i == _e702)), _e700[2i], (2i == _e702)), _e700[3i], (3i == _e702)));
            let _e718 = i_6;
            offset_13 = (4i * _e718);
            let _e720 = offset_13;
            param_144 = _e720;
            let _e721 = lightTexel_u0028_i1_u003b((&param_144));
            source = _e721;
            let _e722 = offset_13;
            param_145 = (_e722 + 1i);
            let _e724 = lightTexel_u0028_i1_u003b((&param_145));
            intensity_1 = _e724;
            let _e725 = intensity_1;
            if !(any((_e725.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e730 = source;
            let _e732 = world_1;
            delta_1 = (_e730.xyz - _e732);
            let _e734 = delta_1;
            let _e735 = delta_1;
            d2_ = dot(_e734, _e735);
            let _e738 = source[3u];
            let _e740 = source[3u];
            r2_ = (_e738 * _e740);
            let _e742 = d2_;
            let _e744 = d2_;
            let _e745 = r2_;
            if ((_e742 <= 0.00000000000000000001f) || (_e744 >= _e745)) {
                continue;
            }
            let _e748 = delta_1;
            let _e749 = d2_;
            toward = (_e748 * inverseSqrt(_e749));
            let _e752 = n_13;
            let _e753 = toward;
            if (dot(_e752, _e753) <= 0f) {
                continue;
            }
            let _e756 = d2_;
            let _e757 = r2_;
            ratio = (_e756 / _e757);
            let _e759 = ratio;
            let _e760 = ratio;
            cutoff = max(0f, (1f - (_e759 * _e760)));
            let _e764 = cutoff;
            let _e765 = cutoff;
            let _e767 = d2_;
            attenuation = ((_e764 * _e765) / max(_e767, 0.0001f));
            let _e771 = intensity_1[3u];
            spot_1 = (_e771 > 0.5f);
            let _e773 = offset_13;
            param_146 = (_e773 + 2i);
            let _e775 = lightTexel_u0028_i1_u003b((&param_146));
            cone = _e775;
            let _e776 = offset_13;
            param_147 = (_e776 + 3i);
            let _e778 = lightTexel_u0028_i1_u003b((&param_147));
            settings_1 = _e778;
            let _e779 = spot_1;
            if _e779 {
                let _e780 = cone;
                let _e782 = toward;
                angle = dot(_e780.xyz, -(_e782));
                let _e785 = angle;
                let _e787 = cone[3u];
                if (_e785 <= _e787) {
                    continue;
                }
                let _e790 = settings_1[0u];
                let _e792 = cone[3u];
                if (_e790 > _e792) {
                    let _e795 = cone[3u];
                    let _e797 = settings_1[0u];
                    let _e798 = angle;
                    let _e800 = attenuation;
                    attenuation = (_e800 * smoothstep(_e795, _e797, _e798));
                }
            }
            let _e803 = settings_1[1u];
            if (_e803 > 0.5f) {
                let _e806 = settings_1[1u];
                let _e809 = d2_;
                param_148 = (i32(_e806) - 1i);
                let _e811 = spot_1;
                param_149 = _e811;
                let _e812 = source;
                param_150 = _e812.xyz;
                let _e814 = toward;
                param_151 = _e814;
                param_152 = sqrt(_e809);
                let _e816 = cone[3u];
                param_153 = _e816;
                let _e817 = localVisibility_u0028_i1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_148), (&param_149), (&param_150), (&param_151), (&param_152), (&param_153));
                let _e818 = attenuation;
                attenuation = (_e818 * _e817);
            }
            let _e820 = shadedBase;
            param_154 = _e820;
            let _e821 = metallic_4;
            param_155 = _e821;
            let _e822 = roughness_7;
            param_156 = _e822;
            let _e823 = n_13;
            param_157 = _e823;
            let _e824 = v_8;
            param_158 = _e824;
            let _e825 = toward;
            param_159 = _e825;
            let _e826 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_154), (&param_155), (&param_156), (&param_157), (&param_158), (&param_159));
            let _e827 = intensity_1;
            let _e830 = attenuation;
            let _e833 = direct_1;
            direct_1 = (_e833 + ((_e826 * _e827.xyz) * (_e830 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e835 = k_3;
            k_3 = (_e835 + 1i);
        }
    }
    let _e837 = shadedBase;
    param_160 = _e837;
    let _e838 = metallic_4;
    param_161 = _e838;
    let _e839 = roughness_7;
    param_162 = _e839;
    let _e840 = ao_3;
    param_163 = _e840;
    let _e841 = n_13;
    param_164 = _e841;
    let _e842 = v_8;
    param_165 = _e842;
    let _e843 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_160), (&param_161), (&param_162), (&param_163), (&param_164), (&param_165), (&param_166));
    let _e844 = param_166;
    reflection_2 = _e844;
    ambient_1 = _e843;
    let _e845 = shadedBase;
    param_167 = _e845;
    let _e846 = metallic_4;
    param_168 = _e846;
    let _e847 = ao_3;
    param_169 = _e847;
    let _e848 = n_13;
    param_170 = _e848;
    let _e849 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_167), (&param_168), (&param_169), (&param_170));
    flash_1 = _e849;
    let _e850 = debugView_u0028_();
    view_1 = _e850;
    let _e851 = view_1;
    if (_e851 != 0i) {
        let _e853 = direct_1;
        let _e854 = flash_1;
        let _e858 = unnamed.sun[3u];
        let _e860 = ambient_1;
        let _e861 = reflection_2;
        let _e865 = unnamed.sun[3u];
        let _e867 = reflection_2;
        let _e870 = unnamed.sun[3u];
        let _e872 = view_1;
        param_171 = _e872;
        let _e873 = base_6;
        param_172 = _e873.xyz;
        let _e875 = n_13;
        param_173 = _e875;
        let _e876 = roughness_7;
        param_174 = _e876;
        param_175 = ((_e853 + _e854) * _e858);
        param_176 = ((_e860 - _e861) * _e865);
        param_177 = (_e867 * _e870);
        let _e877 = shadow_1;
        param_178 = _e877;
        let _e878 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_171), (&param_172), (&param_173), (&param_174), (&param_175), (&param_176), (&param_177), (&param_178));
        return _e878;
    }
    let _e879 = flash_1;
    let _e880 = ambient_1;
    ambient_1 = (_e880 + _e879);
    let _e882 = direct_1;
    let _e883 = ambient_1;
    let _e885 = emission;
    param_179 = ((_e882 + _e883) + _e885);
    let _e887 = applyHaze_u0028_vf3_u003b((&param_179));
    let _e890 = unnamed.sun[3u];
    radiance = (_e887 * _e890);
    let _e892 = transmittedFraction;
    if (_e892 > 0f) {
        let _e894 = n_13;
        let _e895 = v_8;
        fresnelLoss = (0.04f + (0.96f * pow((1f - clamp(dot(_e894, _e895), 0f, 1f)), 5f)));
        let _e902 = n_13;
        param_180 = _e902;
        let _e903 = v_8;
        param_181 = _e903;
        let _e904 = roughness_7;
        param_182 = _e904;
        let _e905 = transmittedLight_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_180), (&param_181), (&param_182));
        let _e906 = base_6;
        let _e909 = transmittedFraction;
        let _e910 = fresnelLoss;
        let _e914 = radiance;
        radiance = (_e914 + ((_e905 * _e906.xyz) * (_e909 * (1f - _e910))));
    }
    let _e917 = surfaceMode[1u];
    if (_e917 > 0.5f) {
        let _e919 = radiance;
        let _e922 = clamp(_e919, vec3(0f), vec3(65504f));
        let _e924 = base_6[3u];
        return vec4<f32>(_e922.x, _e922.y, _e922.z, _e924);
    }
    let _e929 = radiance;
    param_183 = _e929;
    let _e930 = linearToSrgb_u0028_vf3_u003b((&param_183));
    let _e932 = base_6[3u];
    return vec4<f32>(_e930.x, _e930.y, _e930.z, _e932);
}

fn main_1() {
    let _e261 = gl_FragCoord_1;
    let _e264 = unnamed.pixelToNdc;
    let _e268 = unnamed.pixelToNdc;
    let _e270 = ((_e261.xy * _e264.xy) + _e268.zw);
    let _e273 = unnamed.drawTransmission[3u];
    screenPosition = vec4<f32>(_e270.x, _e270.y, 1f, _e273);
    let _e278 = unnamed.drawMaterial;
    let _e279 = _e278.xy;
    let _e281 = unnamed.drawTransmission;
    let _e282 = _e281.yz;
    surfaceMode = vec4<f32>(_e279.x, _e279.y, _e282.x, _e282.y);
    let _e289 = unnamed.drawFactors;
    let _e290 = _e289.xyz;
    let _e293 = unnamed.drawTransmission[0u];
    metalRoughOcclusion = vec4<f32>(_e290.x, _e290.y, _e290.z, _e293);
    let _e298 = physicalColor_u0028_();
    pixel = _e298;
    let _e299 = debugView_u0028_();
    if (_e299 == 0i) {
        let _e301 = softEdge_u0028_();
        let _e303 = pixel[3u];
        pixel[3u] = (_e303 * _e301);
    }
    return;
}

@fragment
fn main(@location(14) @interpolate(flat) mapRegion: vec4<f32>, @location(1) coord: vec4<f32>, @builtin(front_facing) gl_FrontFacing: bool, @location(0) albedo: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(2) world: vec3<f32>, @location(4) shadowCoord: vec3<f32>, @location(3) surfaceNormal: vec3<f32>, @location(7) @interpolate(flat) pointSource: vec4<f32>) -> @location(0) vec4<f32> {
    mapRegion_1 = mapRegion;
    coord_1 = coord;
    gl_FrontFacing_1 = gl_FrontFacing;
    albedo_1 = albedo;
    gl_FragCoord_1 = gl_FragCoord;
    world_1 = world;
    shadowCoord_1 = shadowCoord;
    surfaceNormal_1 = surfaceNormal;
    pointSource_1 = pointSource;
    main_1();
    let _e19 = pixel;
    return _e19;
}
