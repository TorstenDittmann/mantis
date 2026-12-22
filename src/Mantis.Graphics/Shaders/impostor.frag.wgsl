struct ImpostorPoint {
    color: vec3<f32>,
    alpha: f32,
    normal: vec3<f32>,
    material: vec4<f32>,
    reach: f32,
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
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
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
@id(4) override NO_LOCAL_LIGHTS: bool = false;
@id(8) override NO_TRANSMISSION: bool = false;

var<private> snowCover: f32;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(1) @binding(0)
var<uniform> unnamed_1: MantisDraw;
@group(2) @binding(10)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(11)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> screenPosition: vec4<f32>;
var<private> world: vec3<f32>;
var<private> surfaceNormal: vec3<f32>;
@group(2) @binding(8)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(9)
var localLightDataSampler: sampler;
@group(2) @binding(4)
var localShadowMapTexture: texture_2d<f32>;
@group(2) @binding(5)
var localShadowMapSampler: sampler;
var<private> surfaceMode: vec4<f32>;
var<private> coord: vec2<f32>;
@group(2) @binding(6)
var environmentMapTexture: texture_2d<f32>;
@group(2) @binding(7)
var environmentMapSampler: sampler;
@group(2) @binding(16)
var previousDepthTexture: texture_2d<f32>;
@group(2) @binding(17)
var previousDepthSampler: sampler;
@group(2) @binding(14)
var reflectionHistoryTexture: texture_2d<f32>;
@group(2) @binding(15)
var reflectionHistorySampler: sampler;
@group(2) @binding(12)
var ambientOcclusionTexture: texture_2d<f32>;
@group(2) @binding(13)
var ambientOcclusionSampler: sampler;
var<private> albedo: vec4<f32>;
var<private> cardWorld_1: vec3<f32>;
var<private> metalRoughOcclusion: vec4<f32>;
var<private> mapRegion: vec4<f32>;
@group(2) @binding(0)
var atlasTexture: texture_2d<f32>;
@group(2) @binding(1)
var atlasSampler: sampler;
var<private> bakedMaterial: vec4<f32>;
var<private> instanceTint_1: vec3<f32>;
var<private> turn0_1: vec4<f32>;
var<private> turn1_1: vec4<f32>;
var<private> turn2_1: vec4<f32>;
var<private> swayed_1: vec3<f32>;
var<private> pixel: vec4<f32>;
var<private> cardPoint_1: vec3<f32>;
@group(2) @binding(20)
var impostorSurfaceTexture: texture_2d<f32>;
@group(2) @binding(21)
var impostorSurfaceSampler: sampler;
@group(2) @binding(18)
var impostorColorTexture: texture_2d<f32>;
@group(2) @binding(19)
var impostorColorSampler: sampler;
@group(2) @binding(22)
var impostorMaterialTexture: texture_2d<f32>;
@group(2) @binding(23)
var impostorMaterialSampler: sampler;
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewColumns_1: vec3<f32>;
var<private> viewRows_1: vec3<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn softEdge_u0028_() -> f32 {
    var reach: f32;
    var ndc: vec2<f32>;
    var uv: vec2<f32>;
    var d: f32;
    var hit: vec4<f32>;
    var behind: vec3<f32>;
    var gap: f32;
    var local: f32;

    let _e297 = screenPosition[3u];
    reach = _e297;
    let _e298 = reach;
    if (_e298 <= 0f) {
        return 1f;
    }
    let _e300 = screenPosition;
    let _e303 = screenPosition[2u];
    ndc = (_e300.xy / vec2(_e303));
    let _e306 = ndc;
    uv = ((_e306 * 0.5f) + vec2(0.5f));
    let _e311 = uv[1u];
    uv[1u] = (1f - _e311);
    let _e314 = uv;
    let _e315 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e314, 0f);
    d = _e315.x;
    let _e317 = d;
    if (_e317 >= 0.9999998f) {
        return 1f;
    }
    let _e320 = unnamed.cameraInverse;
    let _e321 = ndc;
    let _e322 = d;
    hit = (_e320 * vec4<f32>(_e321.x, _e321.y, _e322, 1f));
    let _e328 = hit[3u];
    let _e329 = hit;
    let _e332 = (_e329.xyz / vec3(_e328));
    hit[0u] = _e332.x;
    hit[1u] = _e332.y;
    hit[2u] = _e332.z;
    let _e339 = hit;
    let _e341 = world;
    behind = (_e339.xyz - _e341);
    let _e343 = behind;
    let _e344 = world;
    let _e346 = unnamed_1.camera;
    if (dot(_e343, (_e344 - _e346.xyz)) > 0f) {
        let _e351 = behind;
        local = length(_e351);
    } else {
        local = 0f;
    }
    let _e353 = local;
    gap = _e353;
    let _e354 = reach;
    let _e355 = gap;
    return smoothstep(0f, _e354, _e355);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e289 = surfaceMode[3u];
    return i32(_e289);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e289 = (*c);
    (*c) = clamp(_e289, vec3(0f), vec3(1f));
    let _e293 = (*c);
    let _e298 = (*c);
    let _e300 = (*c);
    return select(((pow(_e293, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e298 * 12.92f), (_e300 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e289 = (*c_1);
    let _e295 = (*c_1);
    let _e298 = (*c_1);
    return select(pow(((_e289 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e295 / vec3(12.92f)), (_e298 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e291 = unnamed.hazeColors[1i];
    let _e293 = (*light);
    let _e296 = (*light);
    return (_e291.xyz * ((0.42f * pow(_e293, 38f)) + (0.29f * pow(_e296, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e292 = unnamed_1.sun;
    let _e295 = unnamed_1.sun;
    if (dot(_e292.xyz, _e295.xyz) > 0.00000000000000000001f) {
        let _e299 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e299, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e303 = local_1;
    away = _e303;
    let _e305 = unnamed_1.fog;
    let _e309 = unnamed.hazeColors[0i];
    let _e311 = away;
    return mix(_e305.xyz, _e309.xyz, vec3(_e311));
}

fn applyHaze_u0028_vf3_u003b(c_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var path: vec3<f32>;
    var dist: f32;
    var light_2: f32;
    var air: f32;
    var airColor: vec3<f32>;
    var param: f32;
    var param_1: f32;
    var param_2: vec3<f32>;

    let _e299 = unnamed_1.fog[3u];
    if (_e299 <= 0f) {
        let _e301 = (*c_2);
        return _e301;
    }
    let _e302 = world;
    let _e304 = unnamed_1.camera;
    path = (_e302 - _e304.xyz);
    let _e307 = path;
    dist = length(_e307);
    let _e309 = path;
    let _e310 = dist;
    let _e315 = unnamed_1.sun;
    light_2 = max(0f, dot((_e309 / vec3(max(_e310, 0.001f))), _e315.xyz));
    let _e321 = unnamed_1.fog[3u];
    let _e323 = dist;
    let _e328 = world[1u];
    air = (1f - exp(((-(_e321) * max(0f, (_e323 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e328 * 0.05f)), 0f, 1f))))));
    let _e337 = light_2;
    param = _e337;
    let _e338 = hazeColor_u0028_f1_u003b((&param));
    let _e339 = light_2;
    param_1 = _e339;
    let _e340 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e338 + _e340);
    let _e342 = (*c_2);
    let _e343 = airColor;
    param_2 = _e343;
    let _e344 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e345 = air;
    return mix(_e342, _e344, vec3(_e345));
}

fn debugDraw_u0028_() -> i32 {
    let _e289 = surfaceMode[2u];
    return i32(_e289);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e302 = (*view);
    if (_e302 == 1i) {
        let _e304 = (*base);
        param_3 = _e304;
        let _e305 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_3 = _e305;
    } else {
        let _e306 = (*view);
        if (_e306 == 2i) {
            let _e308 = (*n);
            c_3 = clamp(((_e308 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e315 = (*view);
            if (_e315 == 3i) {
                let _e317 = (*roughness);
                c_3 = vec3(_e317);
            } else {
                let _e319 = (*view);
                if (_e319 == 4i) {
                    let _e321 = world;
                    let _e323 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e321, _e323.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e332 = (*view);
                    if (_e332 == 5i) {
                        let _e334 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e334 + 1i)) * 10368889u) & 16777215u);
                        let _e339 = id;
                        let _e343 = id;
                        let _e348 = id;
                        c_3 = (vec3<f32>(f32((_e339 >> u32(16i))), f32(((_e343 >> u32(8i)) & 255u)), f32((_e348 & 255u))) / vec3(255f));
                    } else {
                        let _e354 = (*view);
                        if (_e354 == 6i) {
                            let _e356 = (*direct);
                            param_4 = _e356;
                            let _e357 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_3 = _e357;
                        } else {
                            let _e358 = (*view);
                            if (_e358 == 7i) {
                                let _e360 = (*indirect);
                                param_5 = _e360;
                                let _e361 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_3 = _e361;
                            } else {
                                let _e362 = (*view);
                                if (_e362 == 8i) {
                                    let _e364 = (*reflection);
                                    param_6 = _e364;
                                    let _e365 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_3 = _e365;
                                } else {
                                    let _e366 = (*view);
                                    if (_e366 == 9i) {
                                        let _e368 = (*shadow);
                                        c_3 = vec3(_e368);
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
    let _e370 = c_3;
    return vec4<f32>(_e370.x, _e370.y, _e370.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e294 = unnamed.rainMap[2i][1u];
    side = i32(_e294);
    let _e296 = side;
    let _e298 = (*at);
    (*at) = (_e298 & vec2((_e296 - 1i)));
    let _e301 = (*layer);
    let _e302 = side;
    let _e308 = (*at)[0u];
    let _e313 = (*at)[1u];
    let _e315 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e301 * (_e302 >> u32(2i)))) + (_e308 >> u32(2i))), _e313), 0i);
    let _e317 = (*at)[0u];
    let _e318 = (_e317 & 3i);
    return select(select(select(_e315[0i], _e315[1i], (1i == _e318)), _e315[2i], (2i == _e318)), _e315[3i], (3i == _e318));
}

fn mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, n_1: ptr<function, vec3<f32>>, layer_1: ptr<function, i32>) -> f32 {
    var local_2: f32;
    var window: vec4<f32>;
    var at_1: vec2<f32>;
    var height: f32;
    var first: vec2<f32>;
    var inside: vec2<f32>;
    var texel: vec2<i32>;
    var f: vec2<f32>;
    var above: vec4<f32>;
    var param_7: vec2<i32>;
    var param_8: i32;
    var param_9: vec2<i32>;
    var param_10: i32;
    var param_11: vec2<i32>;
    var param_12: i32;
    var param_13: vec2<i32>;
    var param_14: i32;
    var covered: vec4<f32>;
    var phi_2300_: bool;

    let _e309 = (*layer_1);
    if (_e309 == 0i) {
        let _e314 = unnamed.rainMap[2i][2u];
        local_2 = _e314;
    } else {
        let _e318 = unnamed.rainMap[2i][3u];
        local_2 = _e318;
    }
    let _e319 = local_2;
    if (_e319 < 0.5f) {
        return 0f;
    }
    let _e321 = (*layer_1);
    let _e324 = unnamed.rainMap[_e321];
    window = _e324;
    let _e325 = (*p);
    let _e327 = window;
    let _e330 = (*p)[1u];
    let _e336 = unnamed.rainMap[2i][0u];
    let _e339 = (*n_1);
    at_1 = ((((_e325.xz + (_e327.zw * _e330)) / vec2(_e336)) + (_e339.xz * 1.5f)) - vec2(0.5f));
    let _e346 = (*p)[1u];
    let _e350 = unnamed.rainMap[2i][0u];
    let _e353 = (*n_1)[1u];
    height = (_e346 + ((1.5f * _e350) * _e353));
    let _e356 = at_1;
    first = floor(_e356);
    let _e358 = first;
    let _e359 = window;
    inside = (_e358 - _e359.xy);
    let _e362 = inside;
    let _e364 = any((_e362 < vec2<f32>(0f, 0f)));
    phi_2300_ = _e364;
    if !(_e364) {
        let _e366 = inside;
        let _e370 = unnamed.rainMap[2i][1u];
        phi_2300_ = any((_e366 >= vec2((_e370 - 1f))));
    }
    let _e376 = phi_2300_;
    if _e376 {
        return 0f;
    }
    let _e377 = first;
    texel = vec2<i32>(_e377);
    let _e379 = at_1;
    let _e380 = first;
    f = (_e379 - _e380);
    let _e382 = texel;
    param_7 = _e382;
    let _e383 = (*layer_1);
    param_8 = _e383;
    let _e384 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_7), (&param_8));
    let _e385 = texel;
    param_9 = (_e385 + vec2<i32>(1i, 0i));
    let _e387 = (*layer_1);
    param_10 = _e387;
    let _e388 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_9), (&param_10));
    let _e389 = texel;
    param_11 = (_e389 + vec2<i32>(0i, 1i));
    let _e391 = (*layer_1);
    param_12 = _e391;
    let _e392 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_11), (&param_12));
    let _e393 = texel;
    param_13 = (_e393 + vec2<i32>(1i, 1i));
    let _e395 = (*layer_1);
    param_14 = _e395;
    let _e396 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_13), (&param_14));
    above = vec4<f32>(_e384, _e388, _e392, _e396);
    let _e398 = above;
    let _e399 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e398 > vec4(_e399)));
    let _e404 = covered[0u];
    let _e406 = covered[1u];
    let _e408 = f[0u];
    let _e411 = covered[2u];
    let _e413 = covered[3u];
    let _e415 = f[0u];
    let _e418 = f[1u];
    return mix(mix(_e404, _e406, _e408), mix(_e411, _e413, _e415), _e418);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e292 = (*v);
    let _e293 = (*v);
    length2_ = dot(_e292, _e293);
    let _e295 = length2_;
    if (_e295 > 0.00000000000000000001f) {
        let _e297 = (*v);
        let _e298 = length2_;
        local_3 = (_e297 * inverseSqrt(_e298));
    } else {
        let _e301 = (*fallback);
        local_3 = _e301;
    }
    let _e302 = local_3;
    return _e302;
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

    let _e302 = unnamed.weatherData[1i][3u];
    count = i32(_e302);
    let _e306 = unnamed.weatherData[2i];
    let _e311 = unnamed.weatherData[3i][3u];
    slant = (_e306.xy / vec2(max(_e311, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e315 = i;
        if (_e315 < 8i) {
            let _e317 = i;
            let _e318 = count;
            if (_e317 >= _e318) {
                break;
            }
            let _e320 = i;
            let _e325 = unnamed.weatherData[(4i + (2i * _e320))];
            lo = _e325.xyz;
            let _e327 = i;
            let _e332 = unnamed.weatherData[(5i + (2i * _e327))];
            hi = _e332.xyz;
            let _e335 = lo[1u];
            let _e337 = (*p_1)[1u];
            h = (_e335 - _e337);
            let _e339 = h;
            if (_e339 < 0f) {
                continue;
            }
            let _e341 = (*p_1);
            let _e343 = slant;
            let _e344 = h;
            q = (_e341.xz - (_e343 * _e344));
            let _e348 = q[0u];
            let _e350 = lo[0u];
            let _e353 = hi[0u];
            let _e355 = q[0u];
            let _e359 = q[1u];
            let _e361 = lo[2u];
            let _e364 = hi[2u];
            let _e366 = q[1u];
            inside_1 = min(min((_e348 - _e350), (_e353 - _e355)), min((_e359 - _e361), (_e364 - _e366)));
            let _e370 = h;
            edge = (0.08f + (0.03f * _e370));
            let _e373 = cover;
            let _e374 = edge;
            let _e376 = edge;
            let _e377 = inside_1;
            cover = max(_e373, smoothstep(-(_e374), _e376, _e377));
            continue;
        } else {
            break;
        }
        continuing {
            let _e380 = i;
            i = (_e380 + 1i);
        }
    }
    let _e382 = cover;
    return _e382;
}

fn lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b(base_1: ptr<function, vec3<f32>>, metallic: ptr<function, f32>, ao: ptr<function, f32>, n_2: ptr<function, vec3<f32>>) -> vec3<f32> {
    var flash: f32;
    var cover_1: f32;
    var param_15: vec3<f32>;
    var param_16: vec3<f32>;
    var param_17: vec3<f32>;
    var param_18: vec3<f32>;
    var param_19: vec3<f32>;
    var param_20: i32;
    var open: f32;

    let _e304 = unnamed.weatherData[1i][2u];
    flash = _e304;
    let _e305 = flash;
    if (NO_WEATHER || (_e305 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e308 = world;
    param_15 = _e308;
    let _e309 = shelterCover_u0028_vf3_u003b((&param_15));
    let _e310 = surfaceNormal;
    param_16 = _e310;
    param_17 = vec3<f32>(0f, 1f, 0f);
    let _e311 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_16), (&param_17));
    let _e312 = world;
    param_18 = _e312;
    param_19 = _e311;
    param_20 = 0i;
    let _e313 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_18), (&param_19), (&param_20));
    cover_1 = max(_e309, _e313);
    let _e315 = cover_1;
    open = (1f - (0.75f * _e315));
    let _e318 = flash;
    let _e319 = open;
    let _e323 = unnamed.weatherData[3i];
    let _e326 = (*base_1);
    let _e328 = (*metallic);
    let _e331 = (*ao);
    let _e334 = (*n_2)[1u];
    return (((((_e323.xyz * (_e318 * _e319)) * _e326) * (1f - _e328)) * _e331) * (0.35f + (0.65f * max(_e334, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e290 = (*uv_1);
    let _e291 = (*pitch);
    let _e296 = (*pitch);
    return ((vec2(1f) + (_e290 * (_e291 - 2f))) / vec2(_e296));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2834_: bool;

    let _e290 = (*ray);
    a = abs(_e290);
    let _e293 = a[0u];
    let _e295 = a[1u];
    let _e296 = (_e293 >= _e295);
    phi_2834_ = _e296;
    if _e296 {
        let _e298 = a[0u];
        let _e300 = a[2u];
        phi_2834_ = (_e298 >= _e300);
    }
    let _e303 = phi_2834_;
    if _e303 {
        let _e305 = (*ray)[0u];
        return select(1i, 0i, (_e305 >= 0f));
    }
    let _e309 = a[1u];
    let _e311 = a[2u];
    if (_e309 >= _e311) {
        let _e314 = (*ray)[1u];
        return select(3i, 2i, (_e314 >= 0f));
    }
    let _e318 = (*ray)[2u];
    return select(5i, 4i, (_e318 >= 0f));
}

fn cubeFace_u0028_vf3_u003b_f1_u003b(d_1: ptr<function, vec3<f32>>, pitch_1: ptr<function, f32>) -> vec2<f32> {
    var face: i32;
    var param_21: vec3<f32>;
    var st: vec2<f32>;
    var local_4: f32;
    var local_5: f32;
    var local_6: f32;
    var param_22: vec2<f32>;
    var param_23: f32;

    let _e298 = (*d_1);
    param_21 = _e298;
    let _e299 = pointFace_u0028_vf3_u003b((&param_21));
    face = _e299;
    let _e300 = face;
    if (_e300 < 2i) {
        let _e302 = face;
        if (_e302 == 0i) {
            let _e305 = (*d_1)[2u];
            local_4 = -(_e305);
        } else {
            let _e308 = (*d_1)[2u];
            local_4 = _e308;
        }
        let _e309 = local_4;
        let _e311 = (*d_1)[1u];
        let _e315 = (*d_1)[0u];
        st = (vec2<f32>(_e309, -(_e311)) / vec2(abs(_e315)));
    } else {
        let _e319 = face;
        if (_e319 < 4i) {
            let _e322 = (*d_1)[0u];
            let _e323 = face;
            if (_e323 == 2i) {
                let _e326 = (*d_1)[2u];
                local_5 = _e326;
            } else {
                let _e328 = (*d_1)[2u];
                local_5 = -(_e328);
            }
            let _e330 = local_5;
            let _e333 = (*d_1)[1u];
            st = (vec2<f32>(_e322, _e330) / vec2(abs(_e333)));
        } else {
            let _e337 = face;
            if (_e337 == 4i) {
                let _e340 = (*d_1)[0u];
                local_6 = _e340;
            } else {
                let _e342 = (*d_1)[0u];
                local_6 = -(_e342);
            }
            let _e344 = local_6;
            let _e346 = (*d_1)[1u];
            let _e350 = (*d_1)[2u];
            st = (vec2<f32>(_e344, -(_e346)) / vec2(abs(_e350)));
        }
    }
    let _e354 = face;
    let _e357 = st;
    param_22 = ((_e357 * 0.5f) + vec2(0.5f));
    let _e361 = (*pitch_1);
    param_23 = _e361;
    let _e362 = innerTile_u0028_vf2_u003b_f1_u003b((&param_22), (&param_23));
    return (vec2<f32>(f32(_e354), 0f) + _e362);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_24: vec3<f32>;
    var param_25: f32;

    let _e297 = unnamed.localLights[0i][2u];
    c_4 = _e297;
    let _e301 = unnamed.localLights[0i][3u];
    s = _e301;
    let _e302 = c_4;
    let _e304 = (*direction)[0u];
    let _e306 = s;
    let _e308 = (*direction)[2u];
    let _e312 = (*direction)[1u];
    let _e313 = s;
    let _e315 = (*direction)[0u];
    let _e317 = c_4;
    let _e319 = (*direction)[2u];
    param_24 = vec3<f32>(((_e302 * _e304) - (_e306 * _e308)), _e312, ((_e313 * _e315) + (_e317 * _e319)));
    let _e323 = (*pitch_2);
    param_25 = _e323;
    let _e324 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_24), (&param_25));
    return _e324;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e291 = (*face_1);
    let _e292 = (*layer_2);
    let _e297 = (*grid);
    let _e299 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e291 + vec2<f32>(0f, (6f + (8f * _e292)))) / _e297), 0f);
    return _e299.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e295 = (*roughness_1);
    row = (_e295 * 5f);
    let _e297 = (*face_2);
    let _e298 = row;
    let _e300 = (*layer_3);
    lo_1 = (_e297 + vec2<f32>(0f, (floor(_e298) + (8f * _e300))));
    let _e305 = (*face_2);
    let _e306 = row;
    let _e308 = (*layer_3);
    hi_1 = (_e305 + vec2<f32>(0f, (ceil(_e306) + (8f * _e308))));
    let _e313 = lo_1;
    let _e314 = (*grid_1);
    let _e316 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e313 / _e314), 0f);
    let _e318 = hi_1;
    let _e319 = (*grid_1);
    let _e321 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e318 / _e319), 0f);
    let _e323 = row;
    return mix(_e316.xyz, _e321.xyz, vec3(fract(_e323)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e298 = (*i_1);
    let _e303 = unnamed.reflectionData[(4i + (2i * _e298))];
    center = _e303.xyz;
    let _e305 = (*i_1);
    let _e310 = unnamed.reflectionData[(5i + (2i * _e305))];
    extents = _e310.xyz;
    let _e312 = center;
    let _e313 = extents;
    let _e315 = (*p_2);
    low = ((_e312 - _e313) - _e315);
    let _e317 = center;
    let _e318 = extents;
    let _e320 = (*p_2);
    high = ((_e317 + _e318) - _e320);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e322 = axis;
        if (_e322 < 3i) {
            let _e324 = axis;
            let _e326 = (*r)[_e324];
            if (abs(_e326) >= 0.000001f) {
                let _e329 = t;
                let _e330 = axis;
                let _e332 = low[_e330];
                let _e333 = axis;
                let _e335 = (*r)[_e333];
                let _e337 = axis;
                let _e339 = high[_e337];
                let _e340 = axis;
                let _e342 = (*r)[_e340];
                t = min(_e329, max((_e332 / _e335), (_e339 / _e342)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e346 = axis;
            axis = (_e346 + 1i);
        }
    }
    let _e348 = t;
    if (_e348 < 100000000000000000000000000000f) {
        let _e350 = (*p_2);
        let _e351 = (*r);
        let _e352 = t;
        let _e356 = center;
        local_7 = ((_e350 + (_e351 * max(_e352, 0f))) - _e356);
    } else {
        let _e358 = (*r);
        local_7 = _e358;
    }
    let _e359 = local_7;
    return _e359;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e295 = (*i_2);
    let _e300 = unnamed.reflectionData[(4i + (2i * _e295))];
    shape = _e300;
    let _e301 = (*i_2);
    let _e306 = unnamed.reflectionData[(5i + (2i * _e301))];
    size = _e306;
    let _e307 = size;
    let _e309 = (*p_3);
    let _e310 = shape;
    inside_2 = (_e307.xyz - abs((_e309 - _e310.xyz)));
    let _e316 = inside_2[0u];
    let _e318 = inside_2[1u];
    let _e320 = inside_2[2u];
    margin = min(_e316, min(_e318, _e320));
    let _e323 = margin;
    if (_e323 <= 0f) {
        return 0f;
    }
    let _e326 = shape[3u];
    if (_e326 > 0f) {
        let _e328 = margin;
        let _e330 = shape[3u];
        local_8 = min((_e328 / _e330), 1f);
    } else {
        local_8 = 1f;
    }
    let _e333 = local_8;
    return _e333;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e292 = unnamed.bakedLight[0i];
    let _e295 = (*x);
    let _e296 = (*y);
    let _e299 = textureLoad(environmentMapTexture, (vec2<i32>(_e292.xy) + vec2<i32>(_e295, _e296)), 0i);
    return _e299;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e291 = (*d_2);
    a_1 = abs(_e291);
    let _e293 = (*d_2);
    let _e296 = a_1[0u];
    let _e298 = a_1[1u];
    let _e301 = a_1[2u];
    p_4 = (_e293.xy / vec2(((_e296 + _e298) + _e301)));
    let _e306 = (*d_2)[2u];
    if (_e306 < 0f) {
        let _e308 = p_4;
        let _e314 = p_4[0u];
        let _e318 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e308.yx)) * vec2<f32>(select(-1f, 1f, (_e314 >= 0f)), select(-1f, 1f, (_e318 >= 0f))));
    }
    let _e323 = p_4;
    return ((_e323 * 0.5f) + vec2(0.5f));
}

fn probeLight_u0028_vf3_u003b_vf3_u003b(n_3: ptr<function, vec3<f32>>, v_1: ptr<function, vec3<f32>>) -> vec4<f32> {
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
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var away_1: vec3<f32>;
    var range: f32;
    var tile: vec2<f32>;
    var param_28: vec3<f32>;
    var param_29: vec3<f32>;
    var param_30: vec3<f32>;
    var moments: vec2<f32>;
    var variance: f32;
    var past: f32;
    var seen: f32;
    var param_31: i32;
    var param_32: i32;
    var param_33: i32;
    var param_34: i32;
    var param_35: i32;
    var param_36: i32;
    var param_37: i32;
    var param_38: i32;

    let _e336 = unnamed.bakedLight[3i];
    count_1 = vec3<i32>(_e336.xyz);
    let _e340 = count_1[0u];
    if (_e340 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e344 = unnamed.bakedLight[2i];
    spacing = _e344.xyz;
    let _e346 = count_1;
    last = vec3<f32>((_e346 - vec3(1i)));
    let _e350 = world;
    let _e353 = unnamed.bakedLight[1i];
    let _e356 = spacing;
    cell = ((_e350 - _e353.xyz) / _e356);
    let _e358 = cell;
    let _e360 = cell;
    let _e361 = last;
    beyond = max(max(-(_e358), (_e360 - _e361)), vec3<f32>(0f, 0f, 0f));
    let _e366 = beyond[0u];
    let _e368 = beyond[1u];
    let _e370 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e366, max(_e368, _e370)))), 1f);
    let _e376 = inside_3;
    if (_e376 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e379 = spacing[0u];
    let _e381 = spacing[1u];
    let _e383 = spacing[2u];
    nearest = min(_e379, min(_e381, _e383));
    let _e386 = world;
    let _e387 = (*n_3);
    let _e389 = (*v_1);
    let _e393 = nearest;
    from_ = (_e386 + ((((_e387 * 0.6f) + (_e389 * 0.4f)) * 0.25f) * _e393));
    let _e396 = cell;
    let _e398 = last;
    low_1 = vec3<i32>(clamp(floor(_e396), vec3<f32>(0f, 0f, 0f), _e398));
    let _e401 = cell;
    let _e402 = low_1;
    part = clamp((_e401 - vec3<f32>(_e402)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e409 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e409) / 8i);
    let _e412 = (*n_3);
    across = vec4<f32>(1f, _e412.x, _e412.y, _e412.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e417 = i_3;
        if (_e417 < 8i) {
            let _e419 = i_3;
            let _e421 = i_3;
            let _e425 = i_3;
            corner = vec3<i32>((_e419 & 1i), ((_e421 >> u32(1i)) & 1i), (_e425 >> u32(2i)));
            let _e429 = part;
            let _e432 = part;
            let _e433 = corner;
            share = mix((vec3(1f) - _e429), _e432, vec3<f32>(_e433));
            let _e437 = share[0u];
            let _e439 = share[1u];
            let _e442 = share[2u];
            weight = ((_e437 * _e439) * _e442);
            let _e444 = weight;
            if (_e444 < 0.0001f) {
                continue;
            }
            let _e446 = low_1;
            let _e447 = corner;
            let _e449 = count_1;
            at_2 = min((_e446 + _e447), (_e449 - vec3(1i)));
            let _e454 = at_2[2u];
            let _e456 = count_1[1u];
            let _e459 = at_2[1u];
            let _e462 = count_1[0u];
            let _e465 = at_2[0u];
            index = ((((_e454 * _e456) + _e459) * _e462) + _e465);
            let _e467 = index;
            let _e468 = columns;
            x_1 = ((_e467 - (i32(floor((f32(_e467) / f32(_e468)))) * _e468)) * 8i);
            let _e480 = unnamed.bakedLight[1i][3u];
            let _e482 = index;
            let _e483 = columns;
            y_1 = (i32(_e480) + ((_e482 / _e483) * 9i));
            let _e489 = unnamed.bakedLight[1i];
            let _e491 = at_2;
            let _e493 = spacing;
            probe = (_e489.xyz + (vec3<f32>(_e491) * _e493));
            let _e496 = probe;
            let _e497 = world;
            param_26 = (_e496 - _e497);
            let _e499 = (*n_3);
            param_27 = _e499;
            let _e500 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
            let _e501 = (*n_3);
            facing = ((0.5f * dot(_e500, _e501)) + 0.5f);
            let _e505 = facing;
            let _e506 = facing;
            let _e509 = weight;
            weight = (_e509 * ((_e505 * _e506) + 0.05f));
            let _e511 = from_;
            let _e512 = probe;
            away_1 = (_e511 - _e512);
            let _e514 = away_1;
            range = length(_e514);
            let _e516 = x_1;
            let _e518 = y_1;
            let _e524 = away_1;
            param_28 = _e524;
            let _e525 = (*n_3);
            param_29 = _e525;
            let _e526 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_28), (&param_29));
            param_30 = _e526;
            let _e527 = octahedral_u0028_vf3_u003b((&param_30));
            tile = ((vec2<f32>(f32(_e516), f32((_e518 + 1i))) + vec2(1f)) + (_e527 * 6f));
            let _e532 = unnamed.bakedLight[0i];
            let _e534 = tile;
            let _e536 = textureDimensions(environmentMapTexture, 0i);
            let _e540 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e532.xy + _e534) / vec2<f32>(vec2<i32>(_e536))), 0f);
            moments = _e540.xy;
            let _e542 = range;
            let _e544 = moments[0u];
            if (_e542 > _e544) {
                let _e547 = moments[1u];
                let _e549 = moments[0u];
                let _e551 = moments[0u];
                variance = abs((_e547 - (_e549 * _e551)));
                let _e555 = range;
                let _e557 = moments[0u];
                past = (_e555 - _e557);
                let _e559 = variance;
                let _e560 = variance;
                let _e561 = past;
                let _e562 = past;
                seen = (_e559 / max((_e560 + (_e561 * _e562)), 0.00000001f));
                let _e567 = seen;
                let _e568 = seen;
                let _e570 = seen;
                let _e573 = weight;
                weight = (_e573 * max(((_e567 * _e568) * _e570), 0.0001f));
            }
            let _e575 = x_1;
            param_31 = (_e575 + 3i);
            let _e577 = y_1;
            param_32 = _e577;
            let _e578 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_31), (&param_32));
            if (_e578.x < 0.5f) {
                let _e581 = weight;
                weight = (_e581 * 0.001f);
            }
            let _e583 = weight;
            let _e584 = x_1;
            param_33 = _e584;
            let _e585 = y_1;
            param_34 = _e585;
            let _e586 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_33), (&param_34));
            let _e587 = across;
            let _e589 = x_1;
            param_35 = (_e589 + 1i);
            let _e591 = y_1;
            param_36 = _e591;
            let _e592 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_35), (&param_36));
            let _e593 = across;
            let _e595 = x_1;
            param_37 = (_e595 + 2i);
            let _e597 = y_1;
            param_38 = _e597;
            let _e598 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_37), (&param_38));
            let _e599 = across;
            let _e604 = light_3;
            light_3 = (_e604 + (max(vec3<f32>(dot(_e586, _e587), dot(_e592, _e593), dot(_e598, _e599)), vec3<f32>(0f, 0f, 0f)) * _e583));
            let _e606 = weight;
            let _e607 = total;
            total = (_e607 + _e606);
            continue;
        } else {
            break;
        }
        continuing {
            let _e609 = i_3;
            i_3 = (_e609 + 1i);
        }
    }
    let _e611 = light_3;
    let _e612 = total;
    let _e615 = (_e611 / vec3(max(_e612, 0.000000000001f)));
    let _e616 = inside_3;
    return vec4<f32>(_e615.x, _e615.y, _e615.z, _e616);
}

fn lightmapLight_u0028_vf3_u003b(n_4: ptr<function, vec3<f32>>) -> vec3<f32> {
    var chart: i32;
    var width: i32;
    var place: vec4<f32>;
    var param_39: i32;
    var param_40: i32;
    var at_3: vec2<f32>;
    var size_1: vec2<f32>;
    var light_4: vec3<f32>;
    var from_1: vec3<f32>;
    var flatLight: f32;
    var param_41: vec3<f32>;
    var param_42: vec3<f32>;

    chart = 0i;
    let _e304 = unnamed.bakedLight[0i][2u];
    width = i32(_e304);
    let _e306 = chart;
    let _e307 = width;
    let _e318 = unnamed.bakedLight[2i][3u];
    let _e320 = chart;
    let _e321 = width;
    param_39 = (_e306 - (i32(floor((f32(_e306) / f32(_e307)))) * _e307));
    param_40 = (i32(_e318) + (_e320 / _e321));
    let _e324 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_39), (&param_40));
    place = _e324;
    let _e327 = unnamed.bakedLight[0i];
    let _e329 = place;
    let _e334 = place;
    at_3 = (((_e327.xy + _e329.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e334.zw - vec2(1f))));
    let _e340 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e340));
    let _e343 = at_3;
    let _e344 = size_1;
    let _e346 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e343 / _e344), 0f);
    light_4 = _e346.xyz;
    let _e348 = at_3;
    let _e352 = unnamed.bakedLight[0i][3u];
    let _e355 = size_1;
    let _e357 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e348 + vec2<f32>(0f, _e352)) / _e355), 0f);
    from_1 = _e357.xyz;
    let _e359 = from_1;
    let _e360 = surfaceNormal;
    param_41 = _e360;
    let _e361 = (*n_4);
    param_42 = _e361;
    let _e362 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_41), (&param_42));
    flatLight = (1f + max(dot(_e359, _e362), 0f));
    let _e366 = light_4;
    let _e367 = from_1;
    let _e368 = (*n_4);
    let _e371 = flatLight;
    return (_e366 * clamp(((1f + dot(_e367, _e368)) / _e371), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var phi_5063_: bool;

    phi_5063_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e298 = unnamed.bakedLight[0i][2u];
        phi_5063_ = (_e298 < 0.5f);
    }
    let _e301 = phi_5063_;
    if _e301 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e304 = unnamed.skyLight[1i];
    let _e305 = _e304.xyz;
    if false {
        let _e310 = (*n_5);
        param_43 = _e310;
        let _e311 = lightmapLight_u0028_vf3_u003b((&param_43));
        local_9 = vec4<f32>(_e311.x, _e311.y, _e311.z, 1f);
    } else {
        let _e316 = (*n_5);
        param_44 = _e316;
        let _e317 = (*v_2);
        param_45 = _e317;
        let _e318 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_44), (&param_45));
        local_9 = _e318;
    }
    let _e319 = local_9;
    return (vec4<f32>(_e305.x, _e305.y, _e305.z, 1f) * _e319);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4552_: bool;

    phi_4552_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e292 = unnamed.reflectionData[3i][0u];
        phi_4552_ = (_e292 < 0.5f);
    }
    let _e295 = phi_4552_;
    if _e295 {
        return 1f;
    }
    let _e296 = gl_FragCoord_1;
    let _e299 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e296.xy), 0i);
    return _e299.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e290 = (*ndc_1);
    uv_2 = ((_e290.xy * 0.5f) + vec2(0.5f));
    let _e296 = uv_2[1u];
    uv_2[1u] = (1f - _e296);
    let _e299 = uv_2;
    return _e299;
}

fn screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b(n_6: ptr<function, vec3<f32>>, v_3: ptr<function, vec3<f32>>, roughness_2: ptr<function, f32>) -> vec4<f32> {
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
    var param_46: vec3<f32>;
    var h_1: vec4<f32>;
    var gap_1: f32;
    var lo_2: f32;
    var hi_2: f32;
    var k_1: i32;
    var mid: f32;
    var clip_1: vec4<f32>;
    var ndc_3: vec3<f32>;
    var d_4: f32;
    var param_47: vec3<f32>;
    var clip_2: vec4<f32>;
    var ndc_4: vec3<f32>;
    var uv_3: vec2<f32>;
    var param_48: vec3<f32>;
    var d_5: f32;
    var h_2: vec4<f32>;
    var hit_1: vec3<f32>;
    var before: vec4<f32>;
    var previous: vec3<f32>;
    var back: vec2<f32>;
    var param_49: vec3<f32>;
    var pd: f32;
    var ph: vec4<f32>;
    var tolerance: f32;
    var size_2: vec2<f32>;
    var limit: vec2<f32>;
    var c_5: vec3<f32>;
    var spread: f32;
    var o: vec2<f32>;
    var param_50: vec3<f32>;
    var edge_1: vec2<f32>;
    var confidence: f32;
    var phi_3953_: bool;
    var phi_3960_: bool;
    var phi_3968_: bool;
    var phi_3975_: bool;
    var phi_4108_: bool;
    var phi_4129_: bool;

    let _e345 = unnamed.reflectionData[0i];
    settings = _e345;
    let _e348 = unnamed.reflectionData[1i];
    history = _e348;
    phi_3953_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e353 = unnamed.reflectionData[3i][1u];
        phi_3953_ = (_e353 < 0.5f);
    }
    let _e356 = phi_3953_;
    phi_3960_ = _e356;
    if !(_e356) {
        let _e359 = history[2u];
        phi_3960_ = (_e359 < 0.5f);
    }
    let _e362 = phi_3960_;
    phi_3968_ = _e362;
    if !(_e362) {
        let _e364 = (*roughness_2);
        let _e366 = history[0u];
        phi_3968_ = (_e364 >= _e366);
    }
    let _e369 = phi_3968_;
    phi_3975_ = _e369;
    if !(_e369) {
        let _e372 = settings[0u];
        phi_3975_ = (_e372 <= 0f);
    }
    let _e375 = phi_3975_;
    if _e375 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e376 = (*v_3);
    let _e378 = (*n_6);
    r_1 = reflect(-(_e376), _e378);
    let _e381 = history[0u];
    let _e384 = history[0u];
    let _e385 = (*roughness_2);
    let _e388 = r_1;
    let _e389 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e381), _e384, _e385)) * (1f - smoothstep(0.55f, 0.9f, dot(_e388, _e389))));
    let _e394 = fade;
    if (_e394 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e397 = settings[1u];
    reach_1 = _e397;
    let _e399 = settings[3u];
    thickness = _e399;
    let _e401 = settings[2u];
    steps = i32(_e401);
    let _e404 = unnamed_1.camera;
    let _e406 = world;
    eyeDistance = distance(_e404.xyz, _e406);
    let _e408 = world;
    let _e409 = (*n_6);
    let _e410 = eyeDistance;
    start = (_e408 + (_e409 * max(0.01f, (0.002f * _e410))));
    let _e417 = unnamed.reflectionMatrices[0i];
    let _e418 = start;
    origin = (_e417 * vec4<f32>(_e418.x, _e418.y, _e418.z, 1f));
    let _e426 = unnamed.reflectionMatrices[0i];
    let _e427 = r_1;
    along = (_e426 * vec4<f32>(_e427.x, _e427.y, _e427.z, 0f));
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e433 = k;
        if (_e433 <= 64i) {
            let _e435 = k;
            let _e436 = steps;
            if (_e435 > _e436) {
                break;
            }
            let _e438 = k;
            let _e440 = steps;
            f_1 = (f32(_e438) / f32(_e440));
            let _e443 = reach_1;
            let _e444 = f_1;
            let _e446 = f_1;
            t_1 = ((_e443 * _e444) * _e446);
            let _e448 = origin;
            let _e449 = along;
            let _e450 = t_1;
            clip = (_e448 + (_e449 * _e450));
            let _e454 = clip[3u];
            if (_e454 <= 0f) {
                break;
            }
            let _e456 = clip;
            let _e459 = clip[3u];
            ndc_2 = (_e456.xyz / vec3(_e459));
            let _e462 = ndc_2;
            let _e466 = any((abs(_e462.xy) > vec2<f32>(1f, 1f)));
            phi_4108_ = _e466;
            if !(_e466) {
                let _e469 = ndc_2[2u];
                phi_4108_ = (_e469 > 1f);
            }
            let _e472 = phi_4108_;
            if _e472 {
                break;
            }
            let _e473 = ndc_2;
            param_46 = _e473;
            let _e474 = historyUV_u0028_vf3_u003b((&param_46));
            let _e475 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e474, 0f);
            d_3 = _e475.x;
            let _e477 = d_3;
            let _e478 = (_e477 < 0.9999998f);
            phi_4129_ = _e478;
            if _e478 {
                let _e479 = d_3;
                let _e481 = ndc_2[2u];
                phi_4129_ = (_e479 < _e481);
            }
            let _e484 = phi_4129_;
            if _e484 {
                let _e487 = unnamed.reflectionMatrices[1i];
                let _e488 = ndc_2;
                let _e489 = _e488.xy;
                let _e490 = d_3;
                h_1 = (_e487 * vec4<f32>(_e489.x, _e489.y, _e490, 1f));
                let _e496 = unnamed_1.camera;
                let _e498 = start;
                let _e499 = r_1;
                let _e500 = t_1;
                let _e505 = unnamed_1.camera;
                let _e507 = h_1;
                let _e510 = h_1[3u];
                gap_1 = (distance(_e496.xyz, (_e498 + (_e499 * _e500))) - distance(_e505.xyz, (_e507.xyz / vec3(_e510))));
                let _e515 = gap_1;
                let _e516 = thickness;
                let _e517 = t_1;
                let _e518 = last_1;
                if (_e515 < (_e516 + (_e517 - _e518))) {
                    let _e522 = t_1;
                    found = _e522;
                    break;
                }
            }
            let _e523 = t_1;
            last_1 = _e523;
            continue;
        } else {
            break;
        }
        continuing {
            let _e524 = k;
            k = (_e524 + 1i);
        }
    }
    let _e526 = found;
    if (_e526 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e528 = last_1;
    lo_2 = _e528;
    let _e529 = found;
    hi_2 = _e529;
    k_1 = 0i;
    loop {
        let _e530 = k_1;
        if (_e530 < 6i) {
            let _e532 = lo_2;
            let _e533 = hi_2;
            mid = (0.5f * (_e532 + _e533));
            let _e536 = origin;
            let _e537 = along;
            let _e538 = mid;
            clip_1 = (_e536 + (_e537 * _e538));
            let _e541 = clip_1;
            let _e544 = clip_1[3u];
            ndc_3 = (_e541.xyz / vec3(_e544));
            let _e547 = ndc_3;
            param_47 = _e547;
            let _e548 = historyUV_u0028_vf3_u003b((&param_47));
            let _e549 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e548, 0f);
            d_4 = _e549.x;
            let _e551 = d_4;
            let _e553 = ndc_3[2u];
            if (_e551 < _e553) {
                let _e555 = mid;
                hi_2 = _e555;
            } else {
                let _e556 = mid;
                lo_2 = _e556;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e557 = k_1;
            k_1 = (_e557 + 1i);
        }
    }
    let _e559 = origin;
    let _e560 = along;
    let _e561 = hi_2;
    clip_2 = (_e559 + (_e560 * _e561));
    let _e564 = clip_2;
    let _e567 = clip_2[3u];
    ndc_4 = (_e564.xyz / vec3(_e567));
    let _e570 = ndc_4;
    param_48 = _e570;
    let _e571 = historyUV_u0028_vf3_u003b((&param_48));
    uv_3 = _e571;
    let _e572 = uv_3;
    let _e573 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e572, 0f);
    d_5 = _e573.x;
    let _e575 = d_5;
    if (_e575 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e579 = unnamed.reflectionMatrices[1i];
    let _e580 = ndc_4;
    let _e581 = _e580.xy;
    let _e582 = d_5;
    h_2 = (_e579 * vec4<f32>(_e581.x, _e581.y, _e582, 1f));
    let _e587 = h_2;
    let _e590 = h_2[3u];
    hit_1 = (_e587.xyz / vec3(_e590));
    let _e595 = unnamed.reflectionMatrices[2i];
    let _e596 = hit_1;
    before = (_e595 * vec4<f32>(_e596.x, _e596.y, _e596.z, 1f));
    let _e603 = before[3u];
    if (_e603 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e605 = before;
    let _e608 = before[3u];
    previous = (_e605.xyz / vec3(_e608));
    let _e611 = previous;
    if any((abs(_e611.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e616 = previous;
    param_49 = _e616;
    let _e617 = historyUV_u0028_vf3_u003b((&param_49));
    back = _e617;
    let _e618 = back;
    let _e619 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e618, 0f);
    pd = _e619.x;
    let _e621 = pd;
    if (_e621 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e625 = unnamed.reflectionMatrices[3i];
    let _e626 = previous;
    let _e627 = _e626.xy;
    let _e628 = pd;
    ph = (_e625 * vec4<f32>(_e627.x, _e627.y, _e628, 1f));
    let _e633 = thickness;
    let _e636 = unnamed_1.camera;
    let _e638 = hit_1;
    tolerance = max((0.5f * _e633), (0.02f * distance(_e636.xyz, _e638)));
    let _e642 = ph;
    let _e645 = ph[3u];
    let _e648 = hit_1;
    let _e650 = tolerance;
    if (distance((_e642.xyz / vec3(_e645)), _e648) > _e650) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e652 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e652));
    let _e655 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e655));
    let _e660 = back;
    let _e661 = size_2;
    let _e664 = limit;
    let _e666 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e660, (vec2(0.5f) / _e661), _e664), 0f);
    c_5 = _e666.xyz;
    let _e668 = (*roughness_2);
    let _e669 = (*roughness_2);
    let _e671 = hi_2;
    let _e674 = unnamed_1.camera;
    let _e676 = hit_1;
    spread = min((((_e668 * _e669) * _e671) / max(distance(_e674.xyz, _e676), 0.1f)), 0.05f);
    let _e681 = spread;
    let _e683 = size_2[1u];
    if ((_e681 * _e683) >= 1f) {
        let _e686 = spread;
        let _e688 = size_2[1u];
        let _e691 = size_2[0u];
        let _e693 = spread;
        o = vec2<f32>(((_e686 * _e688) / _e691), _e693);
        let _e695 = back;
        let _e696 = o;
        let _e698 = size_2;
        let _e701 = limit;
        let _e703 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e695 + _e696), (vec2(0.5f) / _e698), _e701), 0f);
        let _e705 = c_5;
        c_5 = (_e705 + _e703.xyz);
        let _e707 = back;
        let _e708 = o;
        let _e710 = size_2;
        let _e713 = limit;
        let _e715 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e707 - _e708), (vec2(0.5f) / _e710), _e713), 0f);
        let _e717 = c_5;
        c_5 = (_e717 + _e715.xyz);
        let _e719 = back;
        let _e721 = o[0u];
        let _e723 = o[1u];
        let _e727 = size_2;
        let _e730 = limit;
        let _e732 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e719 + vec2<f32>(_e721, -(_e723))), (vec2(0.5f) / _e727), _e730), 0f);
        let _e734 = c_5;
        c_5 = (_e734 + _e732.xyz);
        let _e736 = back;
        let _e738 = o[0u];
        let _e741 = o[1u];
        let _e744 = size_2;
        let _e747 = limit;
        let _e749 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e736 + vec2<f32>(-(_e738), _e741)), (vec2(0.5f) / _e744), _e747), 0f);
        let _e751 = c_5;
        c_5 = (_e751 + _e749.xyz);
        let _e753 = c_5;
        c_5 = (_e753 * 0.2f);
    }
    let _e756 = surfaceMode[1u];
    if (_e756 < 0.5f) {
        let _e758 = c_5;
        param_50 = _e758;
        let _e759 = srgbToLinear_u0028_vf3_u003b((&param_50));
        c_5 = _e759;
    }
    let _e762 = unnamed_1.sun[3u];
    let _e764 = c_5;
    c_5 = (_e764 / vec3(max(_e762, 0.000001f)));
    let _e767 = uv_3;
    let _e768 = uv_3;
    let _e772 = back;
    let _e773 = back;
    edge_1 = min(min(_e767, (vec2(1f) - _e768)), min(_e772, (vec2(1f) - _e773)));
    let _e778 = fade;
    let _e780 = edge_1[0u];
    let _e782 = edge_1[1u];
    confidence = (_e778 * smoothstep(0f, 0.06f, min(_e780, _e782)));
    let _e786 = hi_2;
    let _e787 = reach_1;
    let _e791 = confidence;
    confidence = (_e791 * (1f - smoothstep(0.75f, 1f, (_e786 / _e787))));
    let _e793 = c_5;
    let _e794 = max(_e793, vec3<f32>(0f, 0f, 0f));
    let _e795 = confidence;
    let _e797 = settings[0u];
    return vec4<f32>(_e794.x, _e794.y, _e794.z, (_e795 * _e797));
}

fn indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_2: ptr<function, vec3<f32>>, metallic_1: ptr<function, f32>, roughness_3: ptr<function, f32>, ao_1: ptr<function, f32>, n_7: ptr<function, vec3<f32>>, v_4: ptr<function, vec3<f32>>, reflection_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var intensity: f32;
    var traced: vec4<f32>;
    var param_51: vec3<f32>;
    var param_52: vec3<f32>;
    var param_53: f32;
    var baked: vec4<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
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
    var param_56: i32;
    var param_57: vec3<f32>;
    var scale: f32;
    var param_58: i32;
    var param_59: vec3<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var param_62: f32;
    var param_63: vec2<f32>;
    var param_64: f32;
    var param_65: f32;
    var param_66: vec2<f32>;
    var param_67: vec3<f32>;
    var param_68: f32;
    var param_69: vec2<f32>;
    var param_70: f32;
    var param_71: vec2<f32>;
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
    var dark: f32;
    var lut: vec2<f32>;
    var param_83: vec2<f32>;
    var param_84: f32;
    var ab_1: vec2<f32>;
    var f0_: vec3<f32>;
    var f_2: vec3<f32>;

    let _e358 = unnamed.localLights[0i][1u];
    intensity = _e358;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e359 = (*n_7);
    param_51 = _e359;
    let _e360 = (*v_4);
    param_52 = _e360;
    let _e361 = (*roughness_3);
    param_53 = _e361;
    let _e362 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_51), (&param_52), (&param_53));
    traced = _e362;
    let _e363 = screenOcclusion_u0028_();
    let _e364 = (*ao_1);
    (*ao_1) = (_e364 * _e363);
    let _e366 = (*n_7);
    param_54 = _e366;
    let _e367 = (*v_4);
    param_55 = _e367;
    let _e368 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
    baked = _e368;
    let _e369 = intensity;
    if (_e369 < 0f) {
        let _e371 = baked;
        let _e374 = baked[3u];
        let _e377 = (*base_2);
        let _e379 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e371.xyz, vec3(_e374)) * _e377) * (1f - _e379));
        let _e383 = traced[3u];
        if (_e383 > 0f) {
            let _e385 = (*n_7);
            let _e386 = (*v_4);
            nv = clamp(dot(_e385, _e386), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e389 = (*roughness_3);
            let _e390 = c0_;
            let _e392 = c1_;
            q_1 = ((_e390 * _e389) + _e392);
            let _e395 = q_1[0u];
            let _e397 = q_1[0u];
            let _e399 = nv;
            let _e404 = q_1[0u];
            let _e407 = q_1[1u];
            a004_ = ((min((_e395 * _e397), exp2((-9.28f * _e399))) * _e404) + _e407);
            let _e409 = a004_;
            let _e411 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e409) + _e411.zw);
            let _e414 = traced;
            let _e417 = traced[3u];
            let _e419 = (*base_2);
            let _e420 = (*metallic_1);
            let _e424 = ab[0u];
            let _e427 = ab[1u];
            let _e431 = (*ao_1);
            (*reflection_1) = (((_e414.xyz * _e417) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e419, vec3(_e420)) * _e424) + vec3(_e427))) * _e431);
        }
        let _e433 = ambient;
        let _e434 = (*ao_1);
        let _e436 = (*reflection_1);
        return ((_e433 * _e434) + _e436);
    }
    let _e441 = unnamed.reflectionData[2i][1u];
    layers = max(_e441, 1f);
    let _e443 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e443));
    let _e446 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e446).x) / 6f);
    let _e454 = unnamed.bakedLight[3i][3u];
    if (_e454 > 0f) {
        let _e459 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e459;
        let _e460 = textureDimensions(environmentMapTexture, 0i);
        let _e463 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e460)) / vec2(_e463));
    }
    let _e466 = (*v_4);
    let _e468 = (*n_7);
    r_2 = reflect(-(_e466), _e468);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e473 = unnamed.reflectionData[2i][0u];
    probes = i32(_e473);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e475 = i_4;
        if (_e475 < 4i) {
            let _e477 = i_4;
            let _e478 = probes;
            let _e480 = rest;
            if ((_e477 >= _e478) || (_e480 <= 0f)) {
                break;
            }
            let _e483 = i_4;
            param_56 = _e483;
            let _e484 = world;
            param_57 = _e484;
            let _e485 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_56), (&param_57));
            let _e486 = rest;
            w = min(_e485, _e486);
            let _e488 = w;
            if (_e488 <= 0f) {
                continue;
            }
            let _e490 = w;
            let _e491 = i_4;
            let _e497 = unnamed.reflectionData[(5i + (2i * _e491))][3u];
            scale = (_e490 * _e497);
            let _e499 = scale;
            let _e500 = i_4;
            param_58 = _e500;
            let _e501 = world;
            param_59 = _e501;
            let _e502 = r_2;
            param_60 = _e502;
            let _e503 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_58), (&param_59), (&param_60));
            param_61 = _e503;
            let _e504 = pitch_3;
            param_62 = _e504;
            let _e505 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_61), (&param_62));
            let _e506 = i_4;
            param_63 = _e505;
            param_64 = f32((_e506 + 1i));
            let _e509 = (*roughness_3);
            param_65 = _e509;
            let _e510 = grid_2;
            param_66 = _e510;
            let _e511 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_63), (&param_64), (&param_65), (&param_66));
            let _e513 = prefiltered;
            prefiltered = (_e513 + (_e511 * _e499));
            let _e515 = scale;
            let _e516 = (*n_7);
            param_67 = _e516;
            let _e517 = pitch_3;
            param_68 = _e517;
            let _e518 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_67), (&param_68));
            let _e519 = i_4;
            param_69 = _e518;
            param_70 = f32((_e519 + 1i));
            let _e522 = grid_2;
            param_71 = _e522;
            let _e523 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_69), (&param_70), (&param_71));
            let _e525 = irradianceOverPi;
            irradianceOverPi = (_e525 + (_e523 * _e515));
            let _e527 = w;
            let _e528 = rest;
            rest = (_e528 - _e527);
            continue;
        } else {
            break;
        }
        continuing {
            let _e530 = i_4;
            i_4 = (_e530 + 1i);
        }
    }
    let _e532 = rest;
    if (_e532 > 0f) {
        let _e534 = rest;
        let _e535 = intensity;
        let _e537 = r_2;
        param_72 = _e537;
        let _e538 = pitch_3;
        param_73 = _e538;
        let _e539 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
        param_74 = _e539;
        param_75 = 0f;
        let _e540 = (*roughness_3);
        param_76 = _e540;
        let _e541 = grid_2;
        param_77 = _e541;
        let _e542 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
        let _e544 = prefiltered;
        prefiltered = (_e544 + (_e542 * (_e534 * _e535)));
        let _e546 = rest;
        let _e547 = intensity;
        let _e549 = (*n_7);
        param_78 = _e549;
        let _e550 = pitch_3;
        param_79 = _e550;
        let _e551 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
        param_80 = _e551;
        param_81 = 0f;
        let _e552 = grid_2;
        param_82 = _e552;
        let _e553 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
        let _e555 = irradianceOverPi;
        irradianceOverPi = (_e555 + (_e553 * (_e546 * _e547)));
    }
    let _e558 = baked[3u];
    if (_e558 > 0f) {
        let _e560 = baked;
        let _e563 = irradianceOverPi;
        dark = min(1f, (dot(_e560.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e563, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e568 = dark;
        let _e570 = baked[3u];
        let _e572 = prefiltered;
        prefiltered = (_e572 * mix(1f, _e568, _e570));
        let _e574 = irradianceOverPi;
        let _e575 = baked;
        let _e578 = baked[3u];
        irradianceOverPi = mix(_e574, _e575.xyz, vec3(_e578));
    }
    let _e581 = prefiltered;
    let _e582 = traced;
    let _e585 = traced[3u];
    prefiltered = mix(_e581, _e582.xyz, vec3(_e585));
    let _e588 = (*n_7);
    let _e589 = (*v_4);
    let _e592 = (*roughness_3);
    param_83 = vec2<f32>(clamp(dot(_e588, _e589), 0f, 1f), _e592);
    let _e594 = pitch_3;
    param_84 = _e594;
    let _e595 = innerTile_u0028_vf2_u003b_f1_u003b((&param_83), (&param_84));
    lut = _e595;
    let _e596 = lut;
    let _e598 = grid_2;
    let _e600 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e596 + vec2<f32>(0f, 7f)) / _e598), 0f);
    ab_1 = _e600.xy;
    let _e602 = (*base_2);
    let _e603 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e602, vec3(_e603));
    let _e606 = f0_;
    let _e608 = ab_1[0u];
    let _e611 = ab_1[1u];
    f_2 = ((_e606 * _e608) + vec3(_e611));
    let _e614 = (*ao_1);
    let _e615 = prefiltered;
    let _e617 = f_2;
    (*reflection_1) = ((_e615 * _e614) * _e617);
    let _e619 = (*reflection_1);
    let _e620 = (*ao_1);
    let _e621 = irradianceOverPi;
    let _e623 = (*base_2);
    let _e625 = (*metallic_1);
    let _e628 = f_2;
    return (_e619 + ((((_e621 * _e620) * _e623) * (1f - _e625)) * (vec3(1f) - _e628)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e289 = (*index_1);
    let _e291 = (*index_1);
    let _e295 = textureLoad(localLightDataTexture, vec2<i32>((_e289 & 255i), (_e291 >> u32(8i))), 0i);
    return _e295;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_85: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;

    let _e297 = unnamed.localLights[0i][0u];
    let _e300 = (*tile_1);
    at_4 = ((4i * i32(_e297)) + (4i * _e300));
    let _e303 = at_4;
    param_85 = _e303;
    let _e304 = lightTexel_u0028_i1_u003b((&param_85));
    let _e305 = at_4;
    param_86 = (_e305 + 1i);
    let _e307 = lightTexel_u0028_i1_u003b((&param_86));
    let _e308 = at_4;
    param_87 = (_e308 + 2i);
    let _e310 = lightTexel_u0028_i1_u003b((&param_87));
    let _e311 = at_4;
    param_88 = (_e311 + 3i);
    let _e313 = lightTexel_u0028_i1_u003b((&param_88));
    return mat4x4<f32>(vec4<f32>(_e304.x, _e304.y, _e304.z, _e304.w), vec4<f32>(_e307.x, _e307.y, _e307.z, _e307.w), vec4<f32>(_e310.x, _e310.y, _e310.z, _e310.w), vec4<f32>(_e313.x, _e313.y, _e313.z, _e313.w));
}

fn localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b(setting: ptr<function, f32>, spot: ptr<function, bool>, position: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, distanceToLight: ptr<function, f32>, outerCos: ptr<function, f32>) -> f32 {
    var size_3: vec2<f32>;
    var tile_2: vec2<f32>;
    var slot: i32;
    var rows: i32;
    var footprint: f32;
    var normal: vec3<f32>;
    var param_89: vec3<f32>;
    var param_90: vec3<f32>;
    var nl: f32;
    var receiver: vec3<f32>;
    var face_3: i32;
    var local_10: i32;
    var param_91: vec3<f32>;
    var cell_1: vec2<i32>;
    var clip_3: vec4<f32>;
    var param_92: i32;
    var p_5: vec3<f32>;
    var uv_4: vec2<f32>;
    var texel_1: vec2<f32>;
    var first_1: vec2<f32>;
    var origin_1: vec2<f32>;
    var lo_3: vec2<f32>;
    var hi_3: vec2<f32>;
    var f_3: vec2<f32>;
    var z: f32;
    var a_2: f32;
    var b: f32;
    var c_6: f32;
    var d_6: f32;
    var phi_3058_: bool;
    var phi_3069_: bool;

    let _e323 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e323));
    let _e327 = size_3[0u];
    tile_2 = vec2((_e327 / 6f));
    let _e330 = (*setting);
    slot = (i32(_e330) - 1i);
    let _e334 = size_3[1u];
    let _e336 = tile_2[1u];
    rows = i32(((_e334 / _e336) + 0.5f));
    let _e340 = (*distanceToLight);
    let _e343 = tile_2[0u];
    footprint = ((2f * _e340) / _e343);
    let _e345 = (*spot);
    if _e345 {
        let _e346 = (*outerCos);
        let _e347 = (*outerCos);
        let _e352 = (*outerCos);
        let _e356 = footprint;
        footprint = (_e356 * min(1f, (sqrt(max(0f, (1f - (_e346 * _e347)))) / max(0.001f, _e352))));
    }
    let _e358 = surfaceNormal;
    param_89 = _e358;
    param_90 = vec3<f32>(0f, 1f, 0f);
    let _e359 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    normal = _e359;
    let _e360 = normal;
    let _e361 = (*l);
    nl = dot(_e360, _e361);
    let _e363 = nl;
    if (_e363 < 0f) {
        let _e365 = normal;
        normal = -(_e365);
    }
    let _e367 = world;
    let _e368 = footprint;
    let _e369 = normal;
    let _e370 = nl;
    let _e371 = nl;
    let _e377 = (*l);
    receiver = (_e367 + (((_e369 * sqrt(max(0f, (1f - (_e370 * _e371))))) + (_e377 * 0.125f)) * _e368));
    let _e382 = (*spot);
    if _e382 {
        local_10 = 0i;
    } else {
        let _e383 = receiver;
        let _e384 = (*position);
        param_91 = (_e383 - _e384);
        let _e386 = pointFace_u0028_vf3_u003b((&param_91));
        local_10 = _e386;
    }
    let _e387 = local_10;
    face_3 = _e387;
    let _e388 = slot;
    let _e389 = rows;
    let _e391 = face_3;
    let _e393 = slot;
    let _e394 = rows;
    cell_1 = vec2<i32>(((_e388 / _e389) + _e391), (_e393 - (i32(floor((f32(_e393) / f32(_e394)))) * _e394)));
    let _e404 = cell_1[1u];
    let _e407 = cell_1[0u];
    param_92 = ((6i * _e404) + _e407);
    let _e409 = localShadowMatrix_u0028_i1_u003b((&param_92));
    let _e410 = receiver;
    clip_3 = (_e409 * vec4<f32>(_e410.x, _e410.y, _e410.z, 1f));
    let _e417 = clip_3[3u];
    if (_e417 <= 0f) {
        return 1f;
    }
    let _e419 = clip_3;
    let _e422 = clip_3[3u];
    p_5 = (_e419.xyz / vec3(_e422));
    let _e426 = p_5[2u];
    let _e427 = (_e426 < 0f);
    phi_3058_ = _e427;
    if !(_e427) {
        let _e430 = p_5[2u];
        phi_3058_ = (_e430 > 1f);
    }
    let _e433 = phi_3058_;
    phi_3069_ = _e433;
    if !(_e433) {
        let _e435 = p_5;
        phi_3069_ = any((abs(_e435.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e441 = phi_3069_;
    if _e441 {
        return 1f;
    }
    let _e442 = p_5;
    uv_4 = ((_e442.xy * 0.5f) + vec2(0.5f));
    let _e448 = uv_4[1u];
    uv_4[1u] = (1f - _e448);
    let _e451 = uv_4;
    let _e452 = tile_2;
    texel_1 = ((_e451 * _e452) - vec2(0.5f));
    let _e456 = texel_1;
    first_1 = (floor(_e456) + vec2(0.5f));
    let _e460 = tile_2;
    let _e461 = cell_1;
    origin_1 = (_e460 * vec2<f32>(_e461));
    let _e464 = origin_1;
    let _e465 = first_1;
    let _e466 = tile_2;
    let _e471 = size_3;
    lo_3 = ((_e464 + clamp(_e465, vec2<f32>(0.5f, 0.5f), (_e466 - vec2(0.5f)))) / _e471);
    let _e473 = origin_1;
    let _e474 = first_1;
    let _e477 = tile_2;
    let _e482 = size_3;
    hi_3 = ((_e473 + clamp((_e474 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e477 - vec2(0.5f)))) / _e482);
    let _e484 = texel_1;
    f_3 = fract(_e484);
    let _e487 = p_5[2u];
    z = (_e487 - 0.0000005f);
    let _e489 = z;
    let _e490 = lo_3;
    let _e491 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e490, 0f);
    a_2 = step(_e489, _e491.x);
    let _e494 = z;
    let _e496 = hi_3[0u];
    let _e498 = lo_3[1u];
    let _e500 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e496, _e498), 0f);
    b = step(_e494, _e500.x);
    let _e503 = z;
    let _e505 = lo_3[0u];
    let _e507 = hi_3[1u];
    let _e509 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e505, _e507), 0f);
    c_6 = step(_e503, _e509.x);
    let _e512 = z;
    let _e513 = hi_3;
    let _e514 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e513, 0f);
    d_6 = step(_e512, _e514.x);
    let _e517 = a_2;
    let _e518 = b;
    let _e520 = f_3[0u];
    let _e522 = c_6;
    let _e523 = d_6;
    let _e525 = f_3[0u];
    let _e528 = f_3[1u];
    let _e530 = (*setting);
    return mix(mix(mix(_e517, _e518, _e520), mix(_e522, _e523, _e525), _e528), 1f, fract(_e530));
}

fn directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b(base_3: ptr<function, vec3<f32>>, metallic_2: ptr<function, f32>, roughness_4: ptr<function, f32>, highlight: ptr<function, f32>, n_8: ptr<function, vec3<f32>>, v_5: ptr<function, vec3<f32>>, l_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    var h_3: vec3<f32>;
    var param_93: vec3<f32>;
    var param_94: vec3<f32>;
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
    var local_11: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e312 = (*v_5);
    let _e313 = (*l_1);
    param_93 = (_e312 + _e313);
    let _e315 = (*n_8);
    param_94 = _e315;
    let _e316 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_93), (&param_94));
    h_3 = _e316;
    let _e317 = (*n_8);
    let _e318 = (*l_1);
    nl_1 = clamp(dot(_e317, _e318), 0f, 1f);
    let _e321 = (*n_8);
    let _e322 = (*v_5);
    nv_1 = clamp(dot(_e321, _e322), 0f, 1f);
    let _e325 = (*n_8);
    let _e326 = h_3;
    nh = clamp(dot(_e325, _e326), 0f, 1f);
    let _e329 = (*v_5);
    let _e330 = h_3;
    vh = clamp(dot(_e329, _e330), 0f, 1f);
    let _e333 = (*roughness_4);
    let _e334 = (*roughness_4);
    alpha = (_e333 * _e334);
    let _e336 = alpha;
    let _e337 = alpha;
    a2_ = (_e336 * _e337);
    let _e339 = nh;
    let _e340 = nh;
    let _e343 = a2_;
    let _e344 = nh;
    let _e346 = nh;
    f_4 = ((1f - (_e339 * _e340)) + ((_e343 * _e344) * _e346));
    let _e349 = a2_;
    let _e350 = f_4;
    let _e352 = f_4;
    distribution = (_e349 / ((3.1415927f * _e350) * _e352));
    let _e355 = nl_1;
    let _e356 = nv_1;
    let _e357 = nv_1;
    let _e359 = a2_;
    let _e362 = a2_;
    let _e366 = nv_1;
    let _e367 = nl_1;
    let _e368 = nl_1;
    let _e370 = a2_;
    let _e373 = a2_;
    smith = ((_e355 * sqrt((((_e356 * _e357) * (1f - _e359)) + _e362))) + (_e366 * sqrt((((_e367 * _e368) * (1f - _e370)) + _e373))));
    let _e378 = smith;
    if (_e378 > 0f) {
        let _e380 = (*highlight);
        let _e381 = distribution;
        let _e383 = smith;
        local_11 = ((_e380 * _e381) * (0.5f / _e383));
    } else {
        local_11 = 0f;
    }
    let _e386 = local_11;
    specular = _e386;
    let _e387 = vh;
    schlick = pow((1f - _e387), 5f);
    let _e390 = (*base_3);
    let _e393 = specular;
    let _e395 = schlick;
    dielectric = mix((_e390 / vec3(3.1415927f)), vec3(_e393), vec3((0.04f + (0.96f * _e395))));
    let _e400 = (*base_3);
    let _e401 = schlick;
    let _e404 = specular;
    metal = (mix(_e400, vec3<f32>(1f, 1f, 1f), vec3(_e401)) * _e404);
    let _e406 = nl_1;
    let _e408 = dielectric;
    let _e409 = metal;
    let _e410 = (*metallic_2);
    return (mix(_e408, _e409, vec3(_e410)) * (3.1415927f * _e406));
}

fn cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(i_5: ptr<function, i32>, p_6: ptr<function, vec3<f32>>, n_9: ptr<function, vec3<f32>>, dpdx_: ptr<function, vec3<f32>>, dpdy_: ptr<function, vec3<f32>>) -> f32 {
    var texel_2: f32;
    var count_2: f32;
    var size_4: f32;
    var radius: f32;
    var m: mat4x4<f32>;
    var c_7: vec4<f32>;
    var ex: vec3<f32>;
    var ey: vec3<f32>;
    var ux: vec2<f32>;
    var uy: vec2<f32>;
    var uv_5: vec2<f32>;
    var det: f32;
    var slope: vec2<f32>;
    var local_12: vec2<f32>;
    var limit_1: f32;
    var z_1: f32;
    var lo_4: vec2<f32>;
    var hi_4: vec2<f32>;
    var v_6: f32;
    var offset: vec2<f32>;
    var q_2: vec2<f32>;
    var plane: f32;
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

    let _e348 = (*i_5);
    let _e351 = unnamed.cascadeTexels[_e348];
    texel_2 = _e351;
    let _e354 = unnamed.cascadeView[3u];
    count_2 = _e354;
    let _e355 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e355).y);
    let _e361 = unnamed.cascadeSettings[1u];
    let _e362 = texel_2;
    let _e363 = size_4;
    let _e366 = size_4;
    radius = max((_e361 / (_e362 * _e363)), (1.5f / _e366));
    let _e369 = (*i_5);
    let _e372 = unnamed.cascadeMatrices[_e369];
    m = _e372;
    let _e373 = m;
    let _e374 = (*p_6);
    let _e375 = (*n_9);
    let _e376 = texel_2;
    let _e379 = (_e374 + (_e375 * (1.4f * _e376)));
    c_7 = (_e373 * vec4<f32>(_e379.x, _e379.y, _e379.z, 1f));
    let _e385 = m;
    let _e386 = (*dpdx_);
    ex = (_e385 * vec4<f32>(_e386.x, _e386.y, _e386.z, 0f)).xyz;
    let _e393 = m;
    let _e394 = (*dpdy_);
    ey = (_e393 * vec4<f32>(_e394.x, _e394.y, _e394.z, 0f)).xyz;
    let _e401 = ex;
    ux = (_e401.xy * 0.5f);
    let _e404 = ey;
    uy = (_e404.xy * 0.5f);
    let _e407 = c_7;
    uv_5 = ((_e407.xy * 0.5f) + vec2(0.5f));
    let _e413 = uv_5[1u];
    uv_5[1u] = (1f - _e413);
    let _e417 = ux[1u];
    ux[1u] = -(_e417);
    let _e421 = uy[1u];
    uy[1u] = -(_e421);
    let _e425 = ux[0u];
    let _e427 = uy[1u];
    let _e430 = ux[1u];
    let _e432 = uy[0u];
    det = ((_e425 * _e427) - (_e430 * _e432));
    let _e435 = det;
    if (abs(_e435) > 0.00000000000001f) {
        let _e439 = ex[2u];
        let _e441 = uy[1u];
        let _e444 = ey[2u];
        let _e446 = ux[1u];
        let _e450 = ey[2u];
        let _e452 = ux[0u];
        let _e455 = ex[2u];
        let _e457 = uy[0u];
        let _e461 = det;
        local_12 = (vec2<f32>(((_e439 * _e441) - (_e444 * _e446)), ((_e450 * _e452) - (_e455 * _e457))) / vec2(_e461));
    } else {
        local_12 = vec2<f32>(0f, 0f);
    }
    let _e464 = local_12;
    slope = _e464;
    let _e465 = radius;
    let _e467 = texel_2;
    let _e469 = size_4;
    let _e471 = (*i_5);
    let _e474 = unnamed.cascadeDepths[_e471];
    limit_1 = ((((4f * _e465) * _e467) * _e469) / _e474);
    let _e477 = c_7[2u];
    let _e478 = texel_2;
    let _e480 = (*i_5);
    let _e483 = unnamed.cascadeDepths[_e480];
    let _e486 = slope;
    let _e488 = size_4;
    let _e490 = limit_1;
    z_1 = ((_e477 - ((0.6f * _e478) / _e483)) - min((length(_e486) / _e488), _e490));
    let _e493 = size_4;
    lo_4 = vec2((0.5f / _e493));
    let _e496 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e496);
    v_6 = 0f;
    let _e498 = radius;
    offset = (vec2<f32>(-0.326f, -0.406f) * _e498);
    let _e500 = uv_5;
    let _e501 = offset;
    let _e503 = lo_4;
    let _e504 = hi_4;
    q_2 = clamp((_e500 + _e501), _e503, _e504);
    let _e506 = z_1;
    let _e507 = slope;
    let _e508 = offset;
    let _e510 = limit_1;
    let _e512 = limit_1;
    plane = (_e506 + clamp(dot(_e507, _e508), -(_e510), _e512));
    let _e515 = plane;
    let _e516 = (*i_5);
    let _e519 = q_2[0u];
    let _e521 = count_2;
    let _e524 = q_2[1u];
    let _e526 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e516) + _e519) / _e521), _e524), 0f);
    let _e529 = v_6;
    v_6 = (_e529 + step(_e515, _e526.x));
    let _e531 = radius;
    offset_1 = (vec2<f32>(-0.84f, -0.074f) * _e531);
    let _e533 = uv_5;
    let _e534 = offset_1;
    let _e536 = lo_4;
    let _e537 = hi_4;
    q_3 = clamp((_e533 + _e534), _e536, _e537);
    let _e539 = z_1;
    let _e540 = slope;
    let _e541 = offset_1;
    let _e543 = limit_1;
    let _e545 = limit_1;
    plane_1 = (_e539 + clamp(dot(_e540, _e541), -(_e543), _e545));
    let _e548 = plane_1;
    let _e549 = (*i_5);
    let _e552 = q_3[0u];
    let _e554 = count_2;
    let _e557 = q_3[1u];
    let _e559 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e549) + _e552) / _e554), _e557), 0f);
    let _e562 = v_6;
    v_6 = (_e562 + step(_e548, _e559.x));
    let _e564 = radius;
    offset_2 = (vec2<f32>(-0.696f, 0.457f) * _e564);
    let _e566 = uv_5;
    let _e567 = offset_2;
    let _e569 = lo_4;
    let _e570 = hi_4;
    q_4 = clamp((_e566 + _e567), _e569, _e570);
    let _e572 = z_1;
    let _e573 = slope;
    let _e574 = offset_2;
    let _e576 = limit_1;
    let _e578 = limit_1;
    plane_2 = (_e572 + clamp(dot(_e573, _e574), -(_e576), _e578));
    let _e581 = plane_2;
    let _e582 = (*i_5);
    let _e585 = q_4[0u];
    let _e587 = count_2;
    let _e590 = q_4[1u];
    let _e592 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e582) + _e585) / _e587), _e590), 0f);
    let _e595 = v_6;
    v_6 = (_e595 + step(_e581, _e592.x));
    let _e597 = radius;
    offset_3 = (vec2<f32>(-0.203f, 0.621f) * _e597);
    let _e599 = uv_5;
    let _e600 = offset_3;
    let _e602 = lo_4;
    let _e603 = hi_4;
    q_5 = clamp((_e599 + _e600), _e602, _e603);
    let _e605 = z_1;
    let _e606 = slope;
    let _e607 = offset_3;
    let _e609 = limit_1;
    let _e611 = limit_1;
    plane_3 = (_e605 + clamp(dot(_e606, _e607), -(_e609), _e611));
    let _e614 = plane_3;
    let _e615 = (*i_5);
    let _e618 = q_5[0u];
    let _e620 = count_2;
    let _e623 = q_5[1u];
    let _e625 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e615) + _e618) / _e620), _e623), 0f);
    let _e628 = v_6;
    v_6 = (_e628 + step(_e614, _e625.x));
    let _e630 = radius;
    offset_4 = (vec2<f32>(0.962f, -0.195f) * _e630);
    let _e632 = uv_5;
    let _e633 = offset_4;
    let _e635 = lo_4;
    let _e636 = hi_4;
    q_6 = clamp((_e632 + _e633), _e635, _e636);
    let _e638 = z_1;
    let _e639 = slope;
    let _e640 = offset_4;
    let _e642 = limit_1;
    let _e644 = limit_1;
    plane_4 = (_e638 + clamp(dot(_e639, _e640), -(_e642), _e644));
    let _e647 = plane_4;
    let _e648 = (*i_5);
    let _e651 = q_6[0u];
    let _e653 = count_2;
    let _e656 = q_6[1u];
    let _e658 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e648) + _e651) / _e653), _e656), 0f);
    let _e661 = v_6;
    v_6 = (_e661 + step(_e647, _e658.x));
    let _e663 = radius;
    offset_5 = (vec2<f32>(0.473f, -0.48f) * _e663);
    let _e665 = uv_5;
    let _e666 = offset_5;
    let _e668 = lo_4;
    let _e669 = hi_4;
    q_7 = clamp((_e665 + _e666), _e668, _e669);
    let _e671 = z_1;
    let _e672 = slope;
    let _e673 = offset_5;
    let _e675 = limit_1;
    let _e677 = limit_1;
    plane_5 = (_e671 + clamp(dot(_e672, _e673), -(_e675), _e677));
    let _e680 = plane_5;
    let _e681 = (*i_5);
    let _e684 = q_7[0u];
    let _e686 = count_2;
    let _e689 = q_7[1u];
    let _e691 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e681) + _e684) / _e686), _e689), 0f);
    let _e694 = v_6;
    v_6 = (_e694 + step(_e680, _e691.x));
    let _e696 = radius;
    offset_6 = (vec2<f32>(0.519f, 0.767f) * _e696);
    let _e698 = uv_5;
    let _e699 = offset_6;
    let _e701 = lo_4;
    let _e702 = hi_4;
    q_8 = clamp((_e698 + _e699), _e701, _e702);
    let _e704 = z_1;
    let _e705 = slope;
    let _e706 = offset_6;
    let _e708 = limit_1;
    let _e710 = limit_1;
    plane_6 = (_e704 + clamp(dot(_e705, _e706), -(_e708), _e710));
    let _e713 = plane_6;
    let _e714 = (*i_5);
    let _e717 = q_8[0u];
    let _e719 = count_2;
    let _e722 = q_8[1u];
    let _e724 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e714) + _e717) / _e719), _e722), 0f);
    let _e727 = v_6;
    v_6 = (_e727 + step(_e713, _e724.x));
    let _e729 = radius;
    offset_7 = (vec2<f32>(0.185f, -0.893f) * _e729);
    let _e731 = uv_5;
    let _e732 = offset_7;
    let _e734 = lo_4;
    let _e735 = hi_4;
    q_9 = clamp((_e731 + _e732), _e734, _e735);
    let _e737 = z_1;
    let _e738 = slope;
    let _e739 = offset_7;
    let _e741 = limit_1;
    let _e743 = limit_1;
    plane_7 = (_e737 + clamp(dot(_e738, _e739), -(_e741), _e743));
    let _e746 = plane_7;
    let _e747 = (*i_5);
    let _e750 = q_9[0u];
    let _e752 = count_2;
    let _e755 = q_9[1u];
    let _e757 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e747) + _e750) / _e752), _e755), 0f);
    let _e760 = v_6;
    v_6 = (_e760 + step(_e746, _e757.x));
    let _e762 = radius;
    offset_8 = (vec2<f32>(0.507f, 0.064f) * _e762);
    let _e764 = uv_5;
    let _e765 = offset_8;
    let _e767 = lo_4;
    let _e768 = hi_4;
    q_10 = clamp((_e764 + _e765), _e767, _e768);
    let _e770 = z_1;
    let _e771 = slope;
    let _e772 = offset_8;
    let _e774 = limit_1;
    let _e776 = limit_1;
    plane_8 = (_e770 + clamp(dot(_e771, _e772), -(_e774), _e776));
    let _e779 = plane_8;
    let _e780 = (*i_5);
    let _e783 = q_10[0u];
    let _e785 = count_2;
    let _e788 = q_10[1u];
    let _e790 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e780) + _e783) / _e785), _e788), 0f);
    let _e793 = v_6;
    v_6 = (_e793 + step(_e779, _e790.x));
    let _e795 = radius;
    offset_9 = (vec2<f32>(0.896f, 0.412f) * _e795);
    let _e797 = uv_5;
    let _e798 = offset_9;
    let _e800 = lo_4;
    let _e801 = hi_4;
    q_11 = clamp((_e797 + _e798), _e800, _e801);
    let _e803 = z_1;
    let _e804 = slope;
    let _e805 = offset_9;
    let _e807 = limit_1;
    let _e809 = limit_1;
    plane_9 = (_e803 + clamp(dot(_e804, _e805), -(_e807), _e809));
    let _e812 = plane_9;
    let _e813 = (*i_5);
    let _e816 = q_11[0u];
    let _e818 = count_2;
    let _e821 = q_11[1u];
    let _e823 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e813) + _e816) / _e818), _e821), 0f);
    let _e826 = v_6;
    v_6 = (_e826 + step(_e812, _e823.x));
    let _e828 = radius;
    offset_10 = (vec2<f32>(-0.322f, -0.933f) * _e828);
    let _e830 = uv_5;
    let _e831 = offset_10;
    let _e833 = lo_4;
    let _e834 = hi_4;
    q_12 = clamp((_e830 + _e831), _e833, _e834);
    let _e836 = z_1;
    let _e837 = slope;
    let _e838 = offset_10;
    let _e840 = limit_1;
    let _e842 = limit_1;
    plane_10 = (_e836 + clamp(dot(_e837, _e838), -(_e840), _e842));
    let _e845 = plane_10;
    let _e846 = (*i_5);
    let _e849 = q_12[0u];
    let _e851 = count_2;
    let _e854 = q_12[1u];
    let _e856 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e846) + _e849) / _e851), _e854), 0f);
    let _e859 = v_6;
    v_6 = (_e859 + step(_e845, _e856.x));
    let _e861 = radius;
    offset_11 = (vec2<f32>(-0.792f, -0.598f) * _e861);
    let _e863 = uv_5;
    let _e864 = offset_11;
    let _e866 = lo_4;
    let _e867 = hi_4;
    q_13 = clamp((_e863 + _e864), _e866, _e867);
    let _e869 = z_1;
    let _e870 = slope;
    let _e871 = offset_11;
    let _e873 = limit_1;
    let _e875 = limit_1;
    plane_11 = (_e869 + clamp(dot(_e870, _e871), -(_e873), _e875));
    let _e878 = plane_11;
    let _e879 = (*i_5);
    let _e882 = q_13[0u];
    let _e884 = count_2;
    let _e887 = q_13[1u];
    let _e889 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e879) + _e882) / _e884), _e887), 0f);
    let _e892 = v_6;
    v_6 = (_e892 + step(_e878, _e889.x));
    let _e894 = v_6;
    return (_e894 / 12f);
}

fn cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b(p_7: ptr<function, vec3<f32>>, n_10: ptr<function, vec3<f32>>, dpdx_1: ptr<function, vec3<f32>>, dpdy_1: ptr<function, vec3<f32>>) -> f32 {
    var depth: f32;
    var count_3: i32;
    var previous_1: f32;
    var i_6: i32;
    var split: f32;
    var v_7: f32;
    var param_95: i32;
    var param_96: vec3<f32>;
    var param_97: vec3<f32>;
    var param_98: vec3<f32>;
    var param_99: vec3<f32>;
    var band: f32;
    var f_5: f32;
    var local_13: f32;
    var local_14: f32;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;

    let _e312 = (*p_7);
    let _e314 = unnamed_1.camera;
    let _e318 = unnamed.cascadeView;
    depth = dot((_e312 - _e314.xyz), _e318.xyz);
    let _e323 = unnamed.cascadeView[3u];
    count_3 = i32(_e323);
    let _e327 = unnamed.cascadeSettings[3u];
    previous_1 = _e327;
    i_6 = 0i;
    loop {
        let _e328 = i_6;
        if (_e328 < 4i) {
            let _e330 = i_6;
            let _e331 = count_3;
            if (_e330 >= _e331) {
                break;
            }
            let _e333 = i_6;
            let _e336 = unnamed.cascadeSplits[_e333];
            split = _e336;
            let _e337 = depth;
            let _e338 = split;
            if (_e337 <= _e338) {
                let _e340 = i_6;
                param_95 = _e340;
                let _e341 = (*p_7);
                param_96 = _e341;
                let _e342 = (*n_10);
                param_97 = _e342;
                let _e343 = (*dpdx_1);
                param_98 = _e343;
                let _e344 = (*dpdy_1);
                param_99 = _e344;
                let _e345 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_95), (&param_96), (&param_97), (&param_98), (&param_99));
                v_7 = _e345;
                let _e346 = split;
                let _e347 = previous_1;
                let _e351 = unnamed.cascadeSettings[0u];
                band = ((_e346 - _e347) * _e351);
                let _e353 = band;
                if (_e353 > 0f) {
                    let _e355 = split;
                    let _e356 = band;
                    let _e358 = split;
                    let _e359 = depth;
                    local_13 = smoothstep((_e355 - _e356), _e358, _e359);
                } else {
                    local_13 = 0f;
                }
                let _e361 = local_13;
                f_5 = _e361;
                let _e362 = f_5;
                if (_e362 > 0f) {
                    let _e364 = v_7;
                    let _e365 = i_6;
                    let _e367 = count_3;
                    if ((_e365 + 1i) < _e367) {
                        let _e369 = i_6;
                        param_100 = (_e369 + 1i);
                        let _e371 = (*p_7);
                        param_101 = _e371;
                        let _e372 = (*n_10);
                        param_102 = _e372;
                        let _e373 = (*dpdx_1);
                        param_103 = _e373;
                        let _e374 = (*dpdy_1);
                        param_104 = _e374;
                        let _e375 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104));
                        local_14 = _e375;
                    } else {
                        local_14 = 1f;
                    }
                    let _e376 = local_14;
                    let _e377 = f_5;
                    v_7 = mix(_e364, _e376, _e377);
                }
                let _e379 = v_7;
                return _e379;
            }
            let _e380 = split;
            previous_1 = _e380;
            continue;
        } else {
            break;
        }
        continuing {
            let _e381 = i_6;
            i_6 = (_e381 + 1i);
        }
    }
    return 1f;
}

fn visibility_u0028_vf3_u003b(p_8: ptr<function, vec3<f32>>) -> f32 {
    var edge_2: vec2<f32>;
    var fade_1: f32;
    var d_7: vec2<f32>;
    var z_2: f32;
    var v_8: f32;
    var a_3: vec2<f32>;
    var b_1: vec2<f32>;
    var phi_401_: bool;
    var phi_408_: bool;

    let _e296 = (*p_8);
    let _e298 = (*p_8);
    edge_2 = min(_e296.xy, (vec2(1f) - _e298.xy));
    let _e304 = edge_2[0u];
    let _e306 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e304, _e306));
    let _e309 = fade_1;
    let _e310 = (_e309 == 0f);
    phi_401_ = _e310;
    if !(_e310) {
        let _e313 = (*p_8)[2u];
        phi_401_ = (_e313 < 0f);
    }
    let _e316 = phi_401_;
    phi_408_ = _e316;
    if !(_e316) {
        let _e319 = (*p_8)[2u];
        phi_408_ = (_e319 > 1f);
    }
    let _e322 = phi_408_;
    if _e322 {
        return 1f;
    }
    let _e323 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e323)));
    let _e329 = (*p_8)[2u];
    z_2 = (_e329 - 0.00024f);
    let _e331 = z_2;
    let _e332 = (*p_8);
    let _e334 = textureSample(shadowMapTexture, shadowMapSampler, _e332.xy);
    v_8 = step(_e331, _e334.x);
    let _e337 = d_7;
    a_3 = (_e337 * vec2<f32>(0.53f, 1.23f));
    let _e339 = d_7;
    b_1 = (_e339 * vec2<f32>(1.23f, -0.53f));
    let _e341 = z_2;
    let _e342 = (*p_8);
    let _e344 = a_3;
    let _e346 = textureSample(shadowMapTexture, shadowMapSampler, (_e342.xy + _e344));
    let _e349 = z_2;
    let _e350 = (*p_8);
    let _e352 = a_3;
    let _e354 = textureSample(shadowMapTexture, shadowMapSampler, (_e350.xy - _e352));
    let _e358 = v_8;
    v_8 = (_e358 + (step(_e341, _e346.x) + step(_e349, _e354.x)));
    let _e360 = z_2;
    let _e361 = (*p_8);
    let _e363 = b_1;
    let _e365 = textureSample(shadowMapTexture, shadowMapSampler, (_e361.xy + _e363));
    let _e368 = z_2;
    let _e369 = (*p_8);
    let _e371 = b_1;
    let _e373 = textureSample(shadowMapTexture, shadowMapSampler, (_e369.xy - _e371));
    let _e377 = v_8;
    v_8 = (_e377 + (step(_e360, _e365.x) + step(_e368, _e373.x)));
    let _e379 = v_8;
    let _e381 = fade_1;
    return mix(1f, (_e379 * 0.2f), _e381);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e290 = (*p_9);
    a_4 = fract((_e290.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e294 = a_4;
    let _e295 = a_4;
    let _e300 = a_4;
    a_4 = (_e300 + vec3(dot(_e294, (_e295.yzx + vec3(33.33f)))));
    let _e304 = a_4[0u];
    let _e306 = a_4[1u];
    let _e309 = a_4[2u];
    return fract(((_e304 + _e306) * _e309));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;

    let _e295 = (*p_10);
    q_14 = floor(_e295);
    let _e297 = (*p_10);
    f_6 = fract(_e297);
    let _e299 = f_6;
    let _e300 = f_6;
    let _e302 = f_6;
    f_6 = ((_e299 * _e300) * (vec2(3f) - (_e302 * 2f)));
    let _e307 = q_14;
    param_105 = _e307;
    let _e308 = hash21_u0028_vf2_u003b((&param_105));
    let _e309 = q_14;
    param_106 = (_e309 + vec2<f32>(1f, 0f));
    let _e311 = hash21_u0028_vf2_u003b((&param_106));
    let _e313 = f_6[0u];
    let _e315 = q_14;
    param_107 = (_e315 + vec2<f32>(0f, 1f));
    let _e317 = hash21_u0028_vf2_u003b((&param_107));
    let _e318 = q_14;
    param_108 = (_e318 + vec2<f32>(1f, 1f));
    let _e320 = hash21_u0028_vf2_u003b((&param_108));
    let _e322 = f_6[0u];
    let _e325 = f_6[1u];
    return mix(mix(_e308, _e311, _e313), mix(_e317, _e320, _e322), _e325);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_11: f32;
    var param_109: vec2<f32>;
    var param_110: vec2<f32>;
    var param_111: vec2<f32>;

    let _e297 = (*xz);
    let _e298 = (*motion);
    let _e300 = (*time);
    let _e304 = (*motion)[2u];
    p_11 = ((_e297 - (_e298.xy * _e300)) / vec2(_e304));
    let _e307 = p_11;
    param_109 = _e307;
    let _e308 = noise2_u0028_vf2_u003b((&param_109));
    let _e310 = p_11;
    param_110 = ((_e310 * 2.03f) + vec2(7.1f));
    let _e314 = noise2_u0028_vf2_u003b((&param_110));
    let _e317 = p_11;
    param_111 = ((_e317 * 4.11f) + vec2(2.3f));
    let _e321 = noise2_u0028_vf2_u003b((&param_111));
    n_11 = (((0.5f * _e308) + (0.3f * _e314)) + (0.2f * _e321));
    let _e325 = (*layer_4)[2u];
    let _e329 = (*layer_4)[2u];
    let _e332 = n_11;
    return smoothstep(((1f - _e325) - 0.12f), ((1f - _e329) + 0.12f), _e332);
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_12: ptr<function, vec3<f32>>, l_2: ptr<function, vec3<f32>>, time_1: ptr<function, f32>, layer_5: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_2: f32;
    var depth_1: f32;
    var param_112: vec2<f32>;
    var param_113: f32;
    var param_114: vec4<f32>;
    var param_115: vec4<f32>;
    var phi_1840_: bool;
    var phi_1847_: bool;
    var phi_1854_: bool;

    phi_1840_ = NO_CLOUD_SHADOWS;
    if !(NO_CLOUD_SHADOWS) {
        let _e301 = (*layer_5)[1u];
        phi_1840_ = (_e301 <= 0f);
    }
    let _e304 = phi_1840_;
    phi_1847_ = _e304;
    if !(_e304) {
        let _e307 = (*motion_1)[3u];
        phi_1847_ = (_e307 <= 0f);
    }
    let _e310 = phi_1847_;
    phi_1854_ = _e310;
    if !(_e310) {
        let _e313 = (*l_2)[1u];
        phi_1854_ = (_e313 <= 0.01f);
    }
    let _e316 = phi_1854_;
    if _e316 {
        return 1f;
    }
    let _e318 = (*layer_5)[0u];
    let _e320 = (*layer_5)[1u];
    let _e324 = (*p_12)[1u];
    let _e327 = (*l_2)[1u];
    t_2 = (((_e318 + (0.5f * _e320)) - _e324) / _e327);
    let _e329 = t_2;
    if (_e329 <= 0f) {
        return 1f;
    }
    let _e331 = (*p_12);
    let _e333 = (*l_2);
    let _e335 = t_2;
    param_112 = (_e331.xz + (_e333.xz * _e335));
    let _e338 = (*time_1);
    param_113 = _e338;
    let _e339 = (*layer_5);
    param_114 = _e339;
    let _e340 = (*motion_1);
    param_115 = _e340;
    let _e341 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_112), (&param_113), (&param_114), (&param_115));
    let _e343 = (*layer_5)[3u];
    let _e346 = (*layer_5)[1u];
    let _e350 = (*l_2)[1u];
    depth_1 = ((((_e341 * _e343) * _e346) * 0.6f) / _e350);
    let _e352 = depth_1;
    let _e356 = (*motion_1)[3u];
    return mix(1f, exp(-(_e352)), _e356);
}

fn sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(n_12: ptr<function, vec3<f32>>, dpdx_2: ptr<function, vec3<f32>>, dpdy_2: ptr<function, vec3<f32>>, depthSlope: ptr<function, vec2<f32>>, through: ptr<function, f32>) -> f32 {
    var l_3: vec3<f32>;
    var param_116: vec3<f32>;
    var param_117: vec3<f32>;
    var clouds: f32;
    var param_118: vec3<f32>;
    var param_119: vec3<f32>;
    var param_120: f32;
    var param_121: vec4<f32>;
    var param_122: vec4<f32>;
    var shadowCoord: vec3<f32>;
    var param_123: vec3<f32>;
    var param_124: vec3<f32>;
    var b_2: vec3<f32>;
    var local_15: vec3<f32>;
    var param_125: vec3<f32>;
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
    var param_139: vec3<f32>;
    var param_140: vec3<f32>;
    var param_141: vec3<f32>;
    var param_142: vec2<f32>;
    var phi_1960_: bool;

    let _e326 = unnamed_1.sun;
    param_116 = _e326.xyz;
    param_117 = vec3<f32>(0f, 0f, 0f);
    let _e328 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    l_3 = _e328;
    let _e329 = world;
    param_118 = _e329;
    let _e330 = l_3;
    param_119 = _e330;
    let _e333 = unnamed_1.camera[3u];
    param_120 = _e333;
    let _e335 = unnamed.cloudLayer;
    param_121 = _e335;
    let _e337 = unnamed.cloudMotion;
    param_122 = _e337;
    let _e338 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
    clouds = _e338;
    phi_1960_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e342 = unnamed.cascadeView[3u];
        phi_1960_ = (_e342 < 0.5f);
    }
    let _e345 = phi_1960_;
    if _e345 {
        let _e347 = unnamed_1.drawLightProjection;
        let _e348 = world;
        let _e349 = surfaceNormal;
        let _e351 = (_e348 + (_e349 * 0.022f));
        shadowCoord = (_e347 * vec4<f32>(_e351.x, _e351.y, _e351.z, 1f)).xyz;
        let _e358 = shadowCoord;
        let _e362 = ((_e358.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e362.x;
        shadowCoord[1u] = _e362.y;
        let _e367 = (*through);
        if (_e367 > 0f) {
            let _e369 = shadowCoord;
            let _e371 = unnamed_1.drawLightProjection;
            let _e372 = l_3;
            let _e373 = (*through);
            let _e374 = (_e372 * _e373);
            param_123 = (_e369 + ((_e371 * vec4<f32>(_e374.x, _e374.y, _e374.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e383 = visibility_u0028_vf3_u003b((&param_123));
            let _e384 = clouds;
            return (_e383 * _e384);
        }
        let _e386 = shadowCoord;
        param_124 = _e386;
        let _e387 = visibility_u0028_vf3_u003b((&param_124));
        let _e388 = clouds;
        return (_e387 * _e388);
    }
    let _e390 = (*n_12);
    let _e391 = l_3;
    if (dot(_e390, _e391) < 0f) {
        let _e394 = (*n_12);
        local_15 = -(_e394);
    } else {
        let _e396 = (*n_12);
        local_15 = _e396;
    }
    let _e397 = local_15;
    b_2 = _e397;
    let _e398 = (*through);
    if (_e398 > 0f) {
        let _e400 = world;
        let _e401 = l_3;
        let _e402 = (*through);
        param_125 = (_e400 + (_e401 * _e402));
        let _e405 = b_2;
        param_126 = _e405;
        let _e406 = (*dpdx_2);
        param_127 = _e406;
        let _e407 = (*dpdy_2);
        param_128 = _e407;
        let _e408 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e409 = clouds;
        return (_e408 * _e409);
    }
    let _e411 = world;
    param_129 = _e411;
    let _e412 = b_2;
    param_130 = _e412;
    let _e413 = (*dpdx_2);
    param_131 = _e413;
    let _e414 = (*dpdy_2);
    param_132 = _e414;
    let _e415 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131), (&param_132));
    let _e416 = clouds;
    return (_e415 * _e416);
}

fn ripples_u0028_vf2_u003b_f1_u003b(xz_1: ptr<function, vec2<f32>>, time_2: ptr<function, f32>) -> vec2<f32> {
    var slope_1: vec2<f32>;
    var layer_6: i32;
    var p_13: vec2<f32>;
    var cell_2: vec2<f32>;
    var seed: f32;
    var param_143: vec2<f32>;
    var center_1: vec2<f32>;
    var param_144: vec2<f32>;
    var age: f32;
    var d_8: vec2<f32>;
    var r_3: f32;
    var ring: f32;
    var wave: f32;
    var local_16: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e304 = layer_6;
        if (_e304 < 2i) {
            let _e306 = (*xz_1);
            let _e308 = layer_6;
            let _e311 = layer_6;
            p_13 = ((_e306 * 3.1f) + vec2<f32>((f32(_e308) * 17.3f), (f32(_e311) * 7.9f)));
            let _e316 = p_13;
            cell_2 = floor(_e316);
            let _e318 = cell_2;
            let _e319 = layer_6;
            param_143 = (_e318 + vec2((f32(_e319) * 31f)));
            let _e324 = hash21_u0028_vf2_u003b((&param_143));
            seed = _e324;
            let _e325 = cell_2;
            let _e328 = seed;
            let _e329 = cell_2;
            param_144 = (_e329 + vec2(5.7f));
            let _e332 = hash21_u0028_vf2_u003b((&param_144));
            center_1 = ((_e325 + vec2(0.25f)) + (vec2<f32>(_e328, _e332) * 0.5f));
            let _e336 = (*time_2);
            let _e338 = seed;
            age = fract(((_e336 * 1.1f) + (_e338 * 7.3f)));
            let _e342 = p_13;
            let _e343 = center_1;
            d_8 = (_e342 - _e343);
            let _e345 = d_8;
            r_3 = length(_e345);
            let _e347 = r_3;
            let _e348 = age;
            ring = (_e347 - (_e348 * 0.45f));
            let _e351 = ring;
            let _e354 = ring;
            let _e356 = ring;
            let _e361 = age;
            wave = ((sin((_e351 * 42f)) * exp(((-(_e354) * _e356) * 160f))) * (1f - _e361));
            let _e364 = r_3;
            if (_e364 > 0.0001f) {
                let _e366 = d_8;
                let _e367 = r_3;
                let _e370 = wave;
                local_16 = ((_e366 / vec2(_e367)) * _e370);
            } else {
                local_16 = vec2<f32>(0f, 0f);
            }
            let _e372 = local_16;
            let _e373 = slope_1;
            slope_1 = (_e373 + _e372);
            continue;
        } else {
            break;
        }
        continuing {
            let _e375 = layer_6;
            layer_6 = (_e375 + 1i);
        }
    }
    let _e377 = slope_1;
    return (_e377 * 0.5f);
}

fn applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(base_4: ptr<function, vec3<f32>>, metallic_3: ptr<function, f32>, roughness_5: ptr<function, f32>, ao_2: ptr<function, f32>, n_13: ptr<function, vec3<f32>>, geometric: ptr<function, vec3<f32>>) {
    var boxes: f32;
    var param_145: vec3<f32>;
    var cover_2: f32;
    var param_146: vec3<f32>;
    var param_147: vec3<f32>;
    var param_148: i32;
    var wet: f32;
    var snow: f32;
    var param_149: vec3<f32>;
    var param_150: vec3<f32>;
    var param_151: i32;
    var puddles: f32;
    var rings: f32;
    var up: f32;
    var xz_2: vec2<f32>;
    var pattern: f32;
    var param_152: vec2<f32>;
    var param_153: vec2<f32>;
    var param_154: vec2<f32>;
    var w_1: f32;
    var water: f32;
    var slope_2: vec2<f32>;
    var local_17: vec2<f32>;
    var param_155: vec2<f32>;
    var param_156: f32;
    var level: f32;
    var lying: f32;
    var param_157: vec2<f32>;

    let _e322 = world;
    param_145 = _e322;
    let _e323 = shelterCover_u0028_vf3_u003b((&param_145));
    boxes = _e323;
    let _e324 = boxes;
    let _e325 = world;
    param_146 = _e325;
    let _e326 = (*geometric);
    param_147 = _e326;
    param_148 = 0i;
    let _e327 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_146), (&param_147), (&param_148));
    cover_2 = max(_e324, _e327);
    let _e332 = unnamed.weatherData[0i][0u];
    let _e336 = unnamed.weatherData[1i][0u];
    let _e337 = cover_2;
    wet = mix(_e332, _e336, _e337);
    snow = 0f;
    let _e342 = unnamed.weatherData[0i][2u];
    let _e346 = unnamed.weatherData[1i][1u];
    if ((_e342 + _e346) > 0f) {
        let _e352 = unnamed.weatherData[0i][2u];
        let _e356 = unnamed.weatherData[1i][1u];
        let _e357 = boxes;
        let _e358 = world;
        param_149 = _e358;
        let _e359 = (*geometric);
        param_150 = _e359;
        param_151 = 1i;
        let _e360 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_149), (&param_150), (&param_151));
        snow = mix(_e352, _e356, max(_e357, _e360));
    }
    let _e366 = unnamed.weatherData[0i][1u];
    let _e367 = cover_2;
    puddles = (_e366 * (1f - _e367));
    let _e373 = unnamed.weatherData[20i][3u];
    let _e374 = cover_2;
    rings = (_e373 * (1f - _e374));
    let _e378 = (*geometric)[1u];
    up = clamp(_e378, 0f, 1f);
    let _e380 = world;
    let _e385 = unnamed.weatherData[2i][3u];
    xz_2 = (_e380.xz / vec2(max(_e385, 0.001f)));
    let _e389 = xz_2;
    param_152 = _e389;
    let _e390 = noise2_u0028_vf2_u003b((&param_152));
    let _e392 = xz_2;
    param_153 = ((_e392 * 2.7f) + vec2(3.1f));
    let _e396 = noise2_u0028_vf2_u003b((&param_153));
    let _e399 = xz_2;
    param_154 = ((_e399 * 7.3f) + vec2(1.7f));
    let _e403 = noise2_u0028_vf2_u003b((&param_154));
    pattern = (((0.62f * _e390) + (0.26f * _e396)) + (0.12f * _e403));
    let _e406 = wet;
    if (_e406 > 0f) {
        let _e408 = wet;
        let _e409 = up;
        let _e413 = pattern;
        w_1 = ((_e408 * (0.45f + (0.55f * _e409))) * (0.85f + (0.3f * _e413)));
        let _e417 = w_1;
        w_1 = clamp(_e417, 0f, 1f);
        let _e419 = w_1;
        let _e421 = (*metallic_3);
        let _e425 = (*base_4);
        (*base_4) = (_e425 * (1f - ((0.5f * _e419) * (1f - _e421))));
        let _e427 = (*roughness_5);
        let _e428 = (*roughness_5);
        let _e430 = w_1;
        (*roughness_5) = mix(_e427, min(_e428, 0.12f), _e430);
    }
    let _e432 = puddles;
    let _e434 = up;
    if ((_e432 > 0f) && (_e434 > 0.9f)) {
        let _e437 = puddles;
        let _e440 = puddles;
        let _e443 = pattern;
        let _e446 = up;
        water = (smoothstep(((1f - _e437) - 0.04f), ((1f - _e440) + 0.04f), (1f - _e443)) * smoothstep(0.9f, 0.97f, _e446));
        let _e449 = water;
        let _e451 = (*metallic_3);
        let _e455 = (*base_4);
        (*base_4) = (_e455 * (1f - ((0.35f * _e449) * (1f - _e451))));
        let _e457 = (*metallic_3);
        let _e458 = water;
        (*metallic_3) = mix(_e457, 0f, _e458);
        let _e460 = (*roughness_5);
        let _e461 = water;
        (*roughness_5) = mix(_e460, 0.02f, _e461);
        let _e463 = (*ao_2);
        let _e464 = water;
        (*ao_2) = mix(_e463, 1f, _e464);
        let _e466 = rings;
        if (_e466 > 0f) {
            let _e468 = rings;
            let _e469 = world;
            param_155 = _e469.xz;
            let _e473 = unnamed_1.camera[3u];
            param_156 = _e473;
            let _e474 = ripples_u0028_vf2_u003b_f1_u003b((&param_155), (&param_156));
            local_17 = (_e474 * _e468);
        } else {
            local_17 = vec2<f32>(0f, 0f);
        }
        let _e476 = local_17;
        slope_2 = _e476;
        let _e477 = (*n_13);
        let _e479 = slope_2[0u];
        let _e482 = slope_2[1u];
        let _e486 = water;
        (*n_13) = normalize(mix(_e477, normalize(vec3<f32>(-(_e479), 1f, -(_e482))), vec3(_e486)));
    }
    let _e490 = snow;
    if (_e490 > 0f) {
        let _e492 = up;
        level = smoothstep(0.1f, 0.7f, _e492);
        let _e494 = level;
        let _e495 = snow;
        let _e498 = snow;
        let _e501 = pattern;
        let _e504 = world;
        param_157 = (_e504.xz * 9.1f);
        let _e507 = noise2_u0028_vf2_u003b((&param_157));
        lying = (_e494 * smoothstep(((1f - _e495) - 0.1f), ((1f - _e498) + 0.1f), ((1f - (0.5f * _e501)) - (0.5f * _e507))));
        let _e512 = lying;
        snowCover = _e512;
        let _e513 = (*base_4);
        let _e514 = lying;
        (*base_4) = mix(_e513, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e514));
        let _e517 = (*metallic_3);
        let _e518 = lying;
        (*metallic_3) = mix(_e517, 0f, _e518);
        let _e520 = (*roughness_5);
        let _e521 = lying;
        (*roughness_5) = mix(_e520, 0.7f, _e521);
        let _e523 = (*ao_2);
        let _e524 = lying;
        (*ao_2) = mix(_e523, 1f, _e524);
        let _e526 = (*n_13);
        let _e527 = (*geometric);
        let _e528 = lying;
        (*n_13) = normalize(mix(_e526, _e527, vec3(_e528)));
    }
    return;
}

fn mappedNormal_u0028_vf3_u003b_vf3_u003b(n_14: ptr<function, vec3<f32>>, sampleRGB: ptr<function, vec3<f32>>) -> vec3<f32> {
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var uvX: vec2<f32>;
    var uvY: vec2<f32>;
    var det_1: f32;
    var du: vec3<f32>;
    var dv: vec3<f32>;
    var tangent: vec3<f32>;
    var bitangent: vec3<f32>;
    var handedness: f32;
    var local_18: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;

    let _e303 = world;
    let _e304 = dpdx(_e303);
    dx = _e304;
    let _e305 = world;
    let _e306 = dpdy(_e305);
    dy = _e306;
    let _e307 = coord;
    let _e308 = dpdx(_e307);
    uvX = _e308;
    let _e309 = coord;
    let _e310 = dpdy(_e309);
    uvY = _e310;
    let _e312 = uvX[0u];
    let _e314 = uvY[1u];
    let _e317 = uvX[1u];
    let _e319 = uvY[0u];
    det_1 = ((_e312 * _e314) - (_e317 * _e319));
    let _e322 = det_1;
    let _e323 = det_1;
    let _e325 = uvX;
    let _e326 = uvX;
    let _e329 = uvY;
    let _e330 = uvY;
    if ((_e322 * _e323) <= ((0.0000000001f * dot(_e325, _e326)) * dot(_e329, _e330))) {
        let _e334 = (*n_14);
        return _e334;
    }
    let _e335 = dx;
    let _e337 = uvY[1u];
    let _e339 = dy;
    let _e341 = uvX[1u];
    let _e344 = det_1;
    du = (((_e335 * _e337) - (_e339 * _e341)) * sign(_e344));
    let _e347 = dy;
    let _e349 = uvX[0u];
    let _e351 = dx;
    let _e353 = uvY[0u];
    let _e356 = det_1;
    dv = (((_e347 * _e349) - (_e351 * _e353)) * sign(_e356));
    let _e359 = du;
    let _e360 = (*n_14);
    let _e361 = (*n_14);
    let _e362 = du;
    tangent = (_e359 - (_e360 * dot(_e361, _e362)));
    let _e366 = tangent;
    let _e367 = tangent;
    let _e369 = du;
    let _e370 = du;
    if (dot(_e366, _e367) <= (0.0000000001f * dot(_e369, _e370))) {
        let _e374 = (*n_14);
        return _e374;
    }
    let _e375 = tangent;
    tangent = normalize(_e375);
    let _e377 = (*n_14);
    let _e378 = tangent;
    bitangent = cross(_e377, _e378);
    let _e380 = bitangent;
    let _e381 = dv;
    handedness = dot(_e380, _e381);
    let _e383 = handedness;
    let _e384 = handedness;
    let _e386 = dv;
    let _e387 = dv;
    if ((_e383 * _e384) <= (0.0000000001f * dot(_e386, _e387))) {
        let _e391 = (*n_14);
        return _e391;
    }
    let _e392 = (*sampleRGB);
    local_18 = ((_e392 * 2f) - vec3(1f));
    let _e398 = unnamed_1.emissionNormal[3u];
    let _e399 = local_18;
    let _e401 = (_e399.xy * _e398);
    local_18[0u] = _e401.x;
    local_18[1u] = _e401.y;
    let _e406 = tangent;
    let _e408 = local_18[0u];
    let _e410 = bitangent;
    let _e411 = handedness;
    let _e415 = local_18[1u];
    let _e418 = (*n_14);
    let _e420 = local_18[2u];
    param_158 = (((_e406 * _e408) + ((_e410 * sign(_e411)) * _e415)) + (_e418 * _e420));
    let _e423 = (*n_14);
    param_159 = _e423;
    let _e424 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
    return _e424;
}

fn physicalColor_u0028_() -> vec4<f32> {
    var base_5: vec4<f32>;
    var emission: vec3<f32>;
    var orm: vec3<f32>;
    var n_15: vec3<f32>;
    var param_160: vec3<f32>;
    var param_161: vec3<f32>;
    var dpdx_3: vec3<f32>;
    var dpdy_3: vec3<f32>;
    var depthSlope_1: vec2<f32>;
    var tile_3: vec2<f32>;
    var edge_3: vec2<f32>;
    var uv_6: vec2<f32>;
    var colorMap: vec4<f32>;
    var param_162: vec3<f32>;
    var param_163: vec3<f32>;
    var param_164: vec3<f32>;
    var param_165: vec3<f32>;
    var metallic_4: f32;
    var roughness_6: f32;
    var ao_3: f32;
    var thin: vec3<f32>;
    var weather: bool;
    var b_3: vec3<f32>;
    var param_166: vec3<f32>;
    var param_167: vec3<f32>;
    var param_168: vec3<f32>;
    var param_169: f32;
    var param_170: f32;
    var param_171: f32;
    var param_172: vec3<f32>;
    var param_173: vec3<f32>;
    var shadedBase: vec3<f32>;
    var translucent: bool;
    var farBase: vec3<f32>;
    var v_9: vec3<f32>;
    var param_174: vec3<f32>;
    var param_175: vec3<f32>;
    var l_4: vec3<f32>;
    var param_176: vec3<f32>;
    var param_177: vec3<f32>;
    var shadow_1: f32;
    var direct_1: vec3<f32>;
    var param_178: vec3<f32>;
    var param_179: vec3<f32>;
    var local_19: f32;
    var param_180: vec3<f32>;
    var param_181: vec3<f32>;
    var param_182: vec3<f32>;
    var param_183: vec2<f32>;
    var param_184: f32;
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
    var ndc_5: vec2<f32>;
    var tile_4: vec2<i32>;
    var range_1: f32;
    var slice: i32;
    var local_20: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_192: i32;
    var entry: vec2<f32>;
    var local_21: vec2<f32>;
    var k_2: i32;
    var item: i32;
    var i_7: i32;
    var param_193: i32;
    var offset_12: i32;
    var source: vec4<f32>;
    var param_194: i32;
    var intensity_1: vec4<f32>;
    var param_195: i32;
    var delta: vec3<f32>;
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
    var reflected: vec3<f32>;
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
    var behind_1: vec3<f32>;
    var mirrored: vec3<f32>;
    var param_218: vec3<f32>;
    var param_219: f32;
    var param_220: f32;
    var param_221: f32;
    var param_222: vec3<f32>;
    var param_223: vec3<f32>;
    var param_224: vec3<f32>;
    var flash_1: vec3<f32>;
    var param_225: vec3<f32>;
    var param_226: f32;
    var param_227: f32;
    var param_228: vec3<f32>;
    var view_1: i32;
    var param_229: i32;
    var param_230: vec3<f32>;
    var param_231: vec3<f32>;
    var param_232: f32;
    var param_233: vec3<f32>;
    var param_234: vec3<f32>;
    var param_235: vec3<f32>;
    var param_236: f32;
    var radiance: vec3<f32>;
    var param_237: vec3<f32>;
    var param_238: vec3<f32>;
    var phi_5759_: bool;
    var phi_5847_: bool;
    var phi_5855_: bool;
    var phi_5863_: bool;
    var phi_5878_: bool;

    let _e432 = unnamed_1.baseFactor;
    let _e433 = albedo;
    base_5 = (_e432 * _e433);
    let _e436 = unnamed_1.emissionNormal;
    emission = _e436.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e438 = surfaceNormal;
    param_160 = _e438;
    param_161 = vec3<f32>(0f, 1f, 0f);
    let _e439 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    n_15 = _e439;
    let _e440 = cardWorld_1;
    let _e441 = dpdx(_e440);
    dpdx_3 = _e441;
    let _e442 = cardWorld_1;
    let _e443 = dpdy(_e442);
    dpdy_3 = _e443;
    let _e445 = gl_FragCoord_1[2u];
    let _e446 = dpdx(_e445);
    let _e448 = gl_FragCoord_1[2u];
    let _e449 = dpdy(_e448);
    depthSlope_1 = vec2<f32>(_e446, _e449);
    let _e452 = metalRoughOcclusion[3u];
    if (_e452 > 0.5f) {
        let _e454 = mapRegion;
        tile_3 = (_e454.zw * 0.5f);
        let _e457 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e457)));
        let _e462 = mapRegion;
        let _e464 = coord;
        let _e465 = tile_3;
        let _e467 = edge_3;
        let _e468 = edge_3;
        let _e469 = tile_3;
        let _e470 = edge_3;
        uv_6 = (_e462.xy + clamp((_e464 * _e465), _e467, max(_e468, (_e469 - _e470))));
        let _e475 = uv_6;
        let _e476 = textureSample(atlasTexture, atlasSampler, _e475);
        colorMap = _e476;
        let _e477 = colorMap;
        param_162 = _e477.xyz;
        let _e479 = srgbToLinear_u0028_vf3_u003b((&param_162));
        let _e481 = colorMap[3u];
        let _e486 = base_5;
        base_5 = (_e486 * vec4<f32>(_e479.x, _e479.y, _e479.z, _e481));
        let _e488 = uv_6;
        let _e490 = tile_3[0u];
        let _e493 = textureSample(atlasTexture, atlasSampler, (_e488 + vec2<f32>(_e490, 0f)));
        let _e494 = n_15;
        param_163 = _e494;
        param_164 = _e493.xyz;
        let _e496 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_163), (&param_164));
        n_15 = _e496;
        let _e497 = uv_6;
        let _e499 = tile_3[1u];
        let _e502 = textureSample(atlasTexture, atlasSampler, (_e497 + vec2<f32>(0f, _e499)));
        orm = _e502.xyz;
        let _e504 = uv_6;
        let _e505 = tile_3;
        let _e507 = textureSample(atlasTexture, atlasSampler, (_e504 + _e505));
        param_165 = _e507.xyz;
        let _e509 = srgbToLinear_u0028_vf3_u003b((&param_165));
        let _e510 = emission;
        emission = (_e510 * _e509);
    }
    let _e512 = bakedMaterial;
    orm = _e512.xyz;
    let _e515 = metalRoughOcclusion[0u];
    let _e517 = orm[2u];
    metallic_4 = clamp((_e515 * _e517), 0f, 1f);
    let _e521 = metalRoughOcclusion[1u];
    let _e523 = orm[1u];
    roughness_6 = clamp((_e521 * _e523), 0.045f, 1f);
    let _e527 = orm[0u];
    let _e529 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e527, _e529);
    let _e532 = unnamed_1.drawThin;
    thin = _e532.xyz;
    let _e535 = bakedMaterial[3u];
    let _e536 = thin;
    thin = (_e536 * _e535);
    let _e541 = unnamed.weatherData[1i][3u];
    let _e542 = (_e541 > 0f);
    phi_5759_ = _e542;
    if !(_e542) {
        let _e546 = unnamed.weatherData[0i];
        let _e549 = unnamed.weatherData[0i];
        let _e554 = unnamed.weatherData[1i][0u];
        let _e559 = unnamed.weatherData[1i][1u];
        phi_5759_ = (((dot(_e546, _e549) + _e554) + _e559) > 0f);
    }
    let _e563 = phi_5759_;
    weather = _e563;
    if NO_WEATHER {
        weather = false;
    }
    let _e564 = weather;
    if _e564 {
        let _e565 = base_5;
        b_3 = _e565.xyz;
        let _e567 = surfaceNormal;
        param_166 = _e567;
        param_167 = vec3<f32>(0f, 1f, 0f);
        let _e568 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
        let _e569 = b_3;
        param_168 = _e569;
        let _e570 = metallic_4;
        param_169 = _e570;
        let _e571 = roughness_6;
        param_170 = _e571;
        let _e572 = ao_3;
        param_171 = _e572;
        let _e573 = n_15;
        param_172 = _e573;
        param_173 = _e568;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173));
        let _e574 = param_168;
        b_3 = _e574;
        let _e575 = param_169;
        metallic_4 = _e575;
        let _e576 = param_170;
        roughness_6 = _e576;
        let _e577 = param_171;
        ao_3 = _e577;
        let _e578 = param_172;
        n_15 = _e578;
        let _e579 = b_3;
        base_5[0u] = _e579.x;
        base_5[1u] = _e579.y;
        base_5[2u] = _e579.z;
    }
    let _e586 = base_5;
    shadedBase = _e586.xyz;
    let _e588 = metallic_4;
    let _e590 = snowCover;
    let _e593 = thin;
    thin = (_e593 * ((1f - _e588) * (1f - _e590)));
    let _e595 = thin;
    translucent = any((_e595 > vec3<f32>(0f, 0f, 0f)));
    let _e598 = shadedBase;
    let _e599 = thin;
    let _e604 = shadedBase;
    shadedBase = (_e604 / max(vec3<f32>(1f, 1f, 1f), (_e598 * (vec3(1f) + _e599))));
    let _e606 = shadedBase;
    let _e607 = thin;
    farBase = (_e606 * _e607);
    let _e610 = unnamed_1.camera;
    let _e612 = world;
    param_174 = (_e610.xyz - _e612);
    let _e614 = n_15;
    param_175 = _e614;
    let _e615 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    v_9 = _e615;
    let _e617 = unnamed_1.sun;
    param_176 = _e617.xyz;
    param_177 = vec3<f32>(0f, 0f, 0f);
    let _e619 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    l_4 = _e619;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5847_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e623 = unnamed.cascadeView[3u];
        phi_5847_ = (_e623 < 0.5f);
    }
    let _e626 = phi_5847_;
    phi_5855_ = _e626;
    if !(_e626) {
        let _e628 = n_15;
        let _e629 = l_4;
        phi_5855_ = (dot(_e628, _e629) > 0f);
    }
    let _e633 = phi_5855_;
    let _e634 = translucent;
    let _e635 = (_e633 || _e634);
    phi_5863_ = _e635;
    if !(_e635) {
        let _e637 = debugView_u0028_();
        phi_5863_ = (_e637 == 9i);
    }
    let _e640 = phi_5863_;
    if _e640 {
        let _e641 = surfaceNormal;
        param_178 = _e641;
        let _e642 = n_15;
        param_179 = _e642;
        let _e643 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_178), (&param_179));
        let _e644 = translucent;
        phi_5878_ = _e644;
        if _e644 {
            let _e645 = n_15;
            let _e646 = l_4;
            phi_5878_ = (dot(_e645, _e646) < 0f);
        }
        let _e650 = phi_5878_;
        if _e650 {
            let _e653 = unnamed_1.drawThin[3u];
            local_19 = _e653;
        } else {
            local_19 = 0f;
        }
        param_180 = _e643;
        let _e654 = dpdx_3;
        param_181 = _e654;
        let _e655 = dpdy_3;
        param_182 = _e655;
        let _e656 = depthSlope_1;
        param_183 = _e656;
        let _e657 = local_19;
        param_184 = _e657;
        let _e658 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
        shadow_1 = _e658;
        let _e659 = shadow_1;
        if (_e659 > 0f) {
            let _e661 = shadedBase;
            param_185 = _e661;
            let _e662 = metallic_4;
            param_186 = _e662;
            let _e663 = roughness_6;
            param_187 = _e663;
            param_188 = 1f;
            let _e664 = n_15;
            param_189 = _e664;
            let _e665 = v_9;
            param_190 = _e665;
            let _e666 = l_4;
            param_191 = _e666;
            let _e667 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
            direct_1 = _e667;
            let _e668 = translucent;
            if _e668 {
                let _e669 = farBase;
                let _e670 = n_15;
                let _e671 = l_4;
                let _e677 = direct_1;
                direct_1 = (_e677 + (_e669 * (0.96f * max(-(dot(_e670, _e671)), 0f))));
            }
            let _e681 = unnamed.skyLight[0i];
            let _e683 = shadow_1;
            let _e685 = direct_1;
            direct_1 = (_e685 * (_e681.xyz * _e683));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e690 = unnamed.localLights[0i][0u];
    clustered = (_e690 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e692 = clustered;
    if _e692 {
        let _e695 = unnamed.localLights[1i];
        grid_3 = _e695;
        let _e698 = unnamed.localLights[2i];
        slices = _e698;
        let _e699 = screenPosition;
        let _e702 = screenPosition[2u];
        ndc_5 = (_e699.xy / vec2(_e702));
        let _e705 = ndc_5;
        let _e709 = grid_3;
        let _e713 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e705 * 0.5f) + vec2(0.5f)) * _e709.xy)), vec2<f32>(0f, 0f), (_e713.xy - vec2(1f))));
        let _e719 = world;
        let _e721 = unnamed_1.camera;
        range_1 = length((_e719 - _e721.xyz));
        let _e725 = range_1;
        let _e727 = slices[0u];
        if (_e725 <= _e727) {
            local_20 = 0i;
        } else {
            let _e729 = range_1;
            let _e731 = slices[0u];
            let _e735 = slices[1u];
            local_20 = i32(floor((log((_e729 / _e731)) * _e735)));
        }
        let _e739 = local_20;
        slice = _e739;
        let _e740 = slice;
        let _e742 = grid_3[2u];
        if (_e740 < i32(_e742)) {
            let _e745 = slice;
            let _e747 = grid_3[1u];
            let _e751 = tile_4[1u];
            let _e754 = grid_3[0u];
            let _e758 = tile_4[0u];
            cluster = ((((_e745 * i32(_e747)) + _e751) * i32(_e754)) + _e758);
            let _e761 = grid_3[3u];
            let _e763 = cluster;
            param_192 = (i32(_e761) + (_e763 / 2i));
            let _e766 = lightTexel_u0028_i1_u003b((&param_192));
            ranges = _e766;
            let _e767 = cluster;
            if ((_e767 & 1i) == 0i) {
                let _e770 = ranges;
                local_21 = _e770.xy;
            } else {
                let _e772 = ranges;
                local_21 = _e772.zw;
            }
            let _e774 = local_21;
            entry = _e774;
            let _e776 = entry[0u];
            first_2 = i32(_e776);
            let _e779 = entry[1u];
            count_4 = i32(_e779);
        }
    }
    k_2 = 0i;
    loop {
        let _e781 = k_2;
        let _e782 = count_4;
        if (_e781 < _e782) {
            let _e784 = first_2;
            let _e785 = k_2;
            item = (_e784 + _e785);
            let _e790 = unnamed.localLights[2i][2u];
            let _e792 = item;
            param_193 = (i32(_e790) + (_e792 / 4i));
            let _e795 = lightTexel_u0028_i1_u003b((&param_193));
            let _e796 = item;
            let _e797 = (_e796 & 3i);
            i_7 = i32(select(select(select(_e795[0i], _e795[1i], (1i == _e797)), _e795[2i], (2i == _e797)), _e795[3i], (3i == _e797)));
            let _e813 = i_7;
            offset_12 = (4i * _e813);
            let _e815 = offset_12;
            param_194 = _e815;
            let _e816 = lightTexel_u0028_i1_u003b((&param_194));
            source = _e816;
            let _e817 = offset_12;
            param_195 = (_e817 + 1i);
            let _e819 = lightTexel_u0028_i1_u003b((&param_195));
            intensity_1 = _e819;
            let _e820 = intensity_1;
            if !(any((_e820.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e825 = source;
            let _e827 = world;
            delta = (_e825.xyz - _e827);
            let _e829 = delta;
            let _e830 = delta;
            d2_ = dot(_e829, _e830);
            let _e833 = source[3u];
            let _e835 = source[3u];
            r2_ = (_e833 * _e835);
            let _e837 = d2_;
            let _e839 = d2_;
            let _e840 = r2_;
            if ((_e837 <= 0.00000000000000000001f) || (_e839 >= _e840)) {
                continue;
            }
            let _e843 = delta;
            let _e844 = d2_;
            toward = (_e843 * inverseSqrt(_e844));
            let _e847 = n_15;
            let _e848 = toward;
            let _e851 = translucent;
            if ((dot(_e847, _e848) <= 0f) && !(_e851)) {
                continue;
            }
            let _e854 = d2_;
            let _e855 = r2_;
            ratio = (_e854 / _e855);
            let _e857 = ratio;
            let _e858 = ratio;
            cutoff = max(0f, (1f - (_e857 * _e858)));
            let _e862 = cutoff;
            let _e863 = cutoff;
            let _e865 = d2_;
            attenuation = ((_e862 * _e863) / max(_e865, 0.0001f));
            let _e869 = intensity_1[3u];
            spot_1 = (_e869 > 0.5f);
            let _e871 = offset_12;
            param_196 = (_e871 + 2i);
            let _e873 = lightTexel_u0028_i1_u003b((&param_196));
            cone = _e873;
            let _e874 = offset_12;
            param_197 = (_e874 + 3i);
            let _e876 = lightTexel_u0028_i1_u003b((&param_197));
            settings_1 = _e876;
            let _e877 = spot_1;
            if _e877 {
                let _e878 = cone;
                let _e880 = toward;
                angle = dot(_e878.xyz, -(_e880));
                let _e883 = angle;
                let _e885 = cone[3u];
                if (_e883 <= _e885) {
                    continue;
                }
                let _e888 = settings_1[0u];
                let _e890 = cone[3u];
                if (_e888 > _e890) {
                    let _e893 = cone[3u];
                    let _e895 = settings_1[0u];
                    let _e896 = angle;
                    let _e898 = attenuation;
                    attenuation = (_e898 * smoothstep(_e893, _e895, _e896));
                }
            }
            let _e901 = settings_1[1u];
            if (_e901 > 0.5f) {
                let _e903 = d2_;
                let _e906 = settings_1[1u];
                param_198 = _e906;
                let _e907 = spot_1;
                param_199 = _e907;
                let _e908 = source;
                param_200 = _e908.xyz;
                let _e910 = toward;
                param_201 = _e910;
                param_202 = sqrt(_e903);
                let _e912 = cone[3u];
                param_203 = _e912;
                let _e913 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203));
                let _e914 = attenuation;
                attenuation = (_e914 * _e913);
            }
            let _e916 = shadedBase;
            param_204 = _e916;
            let _e917 = metallic_4;
            param_205 = _e917;
            let _e918 = roughness_6;
            param_206 = _e918;
            let _e920 = settings_1[3u];
            param_207 = _e920;
            let _e921 = n_15;
            param_208 = _e921;
            let _e922 = v_9;
            param_209 = _e922;
            let _e923 = toward;
            param_210 = _e923;
            let _e924 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
            reflected = _e924;
            let _e925 = translucent;
            if _e925 {
                let _e926 = farBase;
                let _e927 = n_15;
                let _e928 = toward;
                let _e934 = reflected;
                reflected = (_e934 + (_e926 * (0.96f * max(-(dot(_e927, _e928)), 0f))));
            }
            let _e936 = reflected;
            let _e937 = intensity_1;
            let _e940 = attenuation;
            let _e943 = direct_1;
            direct_1 = (_e943 + ((_e936 * _e937.xyz) * (_e940 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e945 = k_2;
            k_2 = (_e945 + 1i);
        }
    }
    let _e947 = shadedBase;
    param_211 = _e947;
    let _e948 = metallic_4;
    param_212 = _e948;
    let _e949 = roughness_6;
    param_213 = _e949;
    let _e950 = ao_3;
    param_214 = _e950;
    let _e951 = n_15;
    param_215 = _e951;
    let _e952 = v_9;
    param_216 = _e952;
    let _e953 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
    let _e954 = param_217;
    reflection_2 = _e954;
    ambient_1 = _e953;
    let _e955 = translucent;
    if _e955 {
        let _e956 = n_15;
        let _e958 = farBase;
        param_218 = _e958;
        param_219 = 0f;
        param_220 = 1f;
        let _e959 = ao_3;
        param_221 = _e959;
        param_222 = -(_e956);
        let _e960 = v_9;
        param_223 = _e960;
        let _e961 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        let _e962 = param_224;
        mirrored = _e962;
        behind_1 = _e961;
        let _e963 = behind_1;
        let _e964 = mirrored;
        let _e966 = ambient_1;
        ambient_1 = (_e966 + (_e963 - _e964));
    }
    let _e968 = shadedBase;
    param_225 = _e968;
    let _e969 = metallic_4;
    param_226 = _e969;
    let _e970 = ao_3;
    param_227 = _e970;
    let _e971 = n_15;
    param_228 = _e971;
    let _e972 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_225), (&param_226), (&param_227), (&param_228));
    flash_1 = _e972;
    let _e973 = debugView_u0028_();
    view_1 = _e973;
    let _e974 = view_1;
    if (_e974 != 0i) {
        let _e976 = direct_1;
        let _e977 = flash_1;
        let _e981 = unnamed_1.sun[3u];
        let _e983 = ambient_1;
        let _e984 = reflection_2;
        let _e988 = unnamed_1.sun[3u];
        let _e990 = reflection_2;
        let _e993 = unnamed_1.sun[3u];
        let _e995 = view_1;
        param_229 = _e995;
        let _e996 = base_5;
        param_230 = _e996.xyz;
        let _e998 = n_15;
        param_231 = _e998;
        let _e999 = roughness_6;
        param_232 = _e999;
        param_233 = ((_e976 + _e977) * _e981);
        param_234 = ((_e983 - _e984) * _e988);
        param_235 = (_e990 * _e993);
        let _e1000 = shadow_1;
        param_236 = _e1000;
        let _e1001 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235), (&param_236));
        return _e1001;
    }
    let _e1002 = flash_1;
    let _e1003 = ambient_1;
    ambient_1 = (_e1003 + _e1002);
    let _e1005 = direct_1;
    let _e1006 = ambient_1;
    let _e1008 = emission;
    param_237 = ((_e1005 + _e1006) + _e1008);
    let _e1010 = applyHaze_u0028_vf3_u003b((&param_237));
    let _e1013 = unnamed_1.sun[3u];
    radiance = (_e1010 * _e1013);
    let _e1016 = surfaceMode[1u];
    if (_e1016 > 0.5f) {
        let _e1018 = radiance;
        let _e1021 = clamp(_e1018, vec3(0f), vec3(65504f));
        let _e1023 = base_5[3u];
        return vec4<f32>(_e1021.x, _e1021.y, _e1021.z, _e1023);
    }
    let _e1028 = radiance;
    param_238 = _e1028;
    let _e1029 = linearToSrgb_u0028_vf3_u003b((&param_238));
    let _e1031 = base_5[3u];
    return vec4<f32>(_e1029.x, _e1029.y, _e1029.z, _e1031);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_5: ptr<function, vec2<f32>>, cell_3: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e292 = (*lod);
    let _e297 = unnamed_1.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e292)))) / _e297.xy);
    let _e301 = (*cell_3);
    let _e302 = (*at_5);
    let _e303 = inset;
    let _e304 = inset;
    let _e310 = unnamed_1.impostorShape;
    return ((_e301 + clamp(_e302, _e303, (vec2(1f) - _e304))) / _e310.yz);
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view_2: ptr<function, vec4<f32>>, cell_4: ptr<function, vec2<f32>>, toward_1: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d_9: vec3<f32>;
    var right: vec3<f32>;
    var up_1: vec3<f32>;
    var level_1: f32;
    var wide: f32;
    var tall: f32;
    var size_5: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_6: vec2<f32>;
    var along_1: vec2<f32>;
    var uv_7: vec2<f32>;
    var depth_2: f32;
    var param_239: vec2<f32>;
    var param_240: vec2<f32>;
    var param_241: f32;
    var reach_2: f32;
    var param_242: vec2<f32>;
    var param_243: vec2<f32>;
    var param_244: f32;
    var base_6: vec4<f32>;
    var weight_1: f32;
    var shape_1: vec4<f32>;
    var tilt: vec2<f32>;
    var phi_6679_: bool;

    let _e318 = (*view_2)[3u];
    if (_e318 <= 0f) {
        return;
    }
    let _e320 = (*view_2);
    d_9 = _e320.xyz;
    let _e323 = d_9[2u];
    let _e325 = d_9[0u];
    right = normalize(vec3<f32>(_e323, 0f, -(_e325)));
    let _e329 = d_9;
    let _e330 = right;
    up_1 = cross(_e329, _e330);
    let _e332 = d_9;
    level_1 = length(_e332.xz);
    let _e337 = unnamed_1.impostorCenter[3u];
    wide = _e337;
    let _e340 = unnamed_1.impostorShape[0u];
    tall = _e340;
    let _e341 = wide;
    let _e342 = tall;
    let _e343 = level_1;
    let _e345 = wide;
    let _e347 = d_9[1u];
    size_5 = vec2<f32>(_e341, ((_e342 * _e343) + (_e345 * _e347)));
    let _e351 = wide;
    let _e352 = level_1;
    let _e354 = tall;
    let _e356 = d_9[1u];
    deep = ((_e351 * _e352) + (_e354 * _e356));
    let _e359 = (*toward_1);
    let _e360 = d_9;
    lean = max(dot(_e359, _e360), 0.3f);
    let _e363 = cardPoint_1;
    let _e364 = right;
    let _e366 = cardPoint_1;
    let _e367 = up_1;
    at_6 = vec2<f32>(dot(_e363, _e364), dot(_e366, _e367));
    let _e370 = (*toward_1);
    let _e371 = right;
    let _e373 = (*toward_1);
    let _e374 = up_1;
    along_1 = vec2<f32>(dot(_e370, _e371), dot(_e373, _e374));
    let _e377 = at_6;
    let _e379 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e377) / _e379));
    let _e382 = uv_7;
    param_239 = _e382;
    let _e383 = (*cell_4);
    param_240 = _e383;
    let _e384 = (*lod_1);
    param_241 = _e384;
    let _e385 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_239), (&param_240), (&param_241));
    let _e386 = (*lod_1);
    let _e387 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e385, _e386);
    depth_2 = ((_e387.z * 2f) - 1f);
    let _e391 = depth_2;
    let _e392 = deep;
    let _e394 = cardPoint_1;
    let _e395 = d_9;
    let _e398 = lean;
    reach_2 = (((_e391 * _e392) - dot(_e394, _e395)) / _e398);
    let _e400 = at_6;
    let _e401 = along_1;
    let _e402 = reach_2;
    let _e406 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e400 + (_e401 * _e402))) / _e406));
    let _e409 = uv_7;
    let _e411 = any((_e409 < vec2<f32>(0f, 0f)));
    phi_6679_ = _e411;
    if !(_e411) {
        let _e413 = uv_7;
        phi_6679_ = any((_e413 > vec2<f32>(1f, 1f)));
    }
    let _e417 = phi_6679_;
    if _e417 {
        return;
    }
    let _e418 = uv_7;
    param_242 = _e418;
    let _e419 = (*cell_4);
    param_243 = _e419;
    let _e420 = (*lod_1);
    param_244 = _e420;
    let _e421 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_242), (&param_243), (&param_244));
    uv_7 = _e421;
    let _e422 = uv_7;
    let _e423 = (*lod_1);
    let _e424 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e422, _e423);
    base_6 = _e424;
    let _e426 = (*view_2)[3u];
    let _e428 = base_6[3u];
    weight_1 = (_e426 * _e428);
    let _e430 = weight_1;
    if (_e430 <= 0f) {
        return;
    }
    let _e432 = weight_1;
    let _e434 = (*sum).alpha;
    (*sum).alpha = (_e434 + _e432);
    let _e437 = uv_7;
    let _e438 = (*lod_1);
    let _e439 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e437, _e438);
    shape_1 = _e439;
    let _e440 = shape_1;
    tilt = ((_e440.xy * 2f) - vec2(1f));
    let _e445 = weight_1;
    let _e446 = base_6;
    let _e450 = (*sum).color;
    (*sum).color = (_e450 + (_e446.xyz * _e445));
    let _e453 = weight_1;
    let _e454 = right;
    let _e456 = tilt[0u];
    let _e458 = up_1;
    let _e460 = tilt[1u];
    let _e463 = d_9;
    let _e464 = tilt;
    let _e465 = tilt;
    let _e474 = (*sum).normal;
    (*sum).normal = (_e474 + ((((_e454 * _e456) + (_e458 * _e460)) + (_e463 * sqrt(max(0f, (1f - dot(_e464, _e465)))))) * _e453));
    let _e477 = weight_1;
    let _e478 = uv_7;
    let _e479 = (*lod_1);
    let _e482 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e478, max((_e479 - 1f), 0f));
    let _e483 = _e482.xyz;
    let _e485 = shape_1[3u];
    let _e492 = (*sum).material;
    (*sum).material = (_e492 + (vec4<f32>(_e483.x, _e483.y, _e483.z, _e485) * _e477));
    let _e495 = weight_1;
    let _e496 = reach_2;
    let _e499 = (*sum).reach;
    (*sum).reach = (_e499 + (_e495 * _e496));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal_1: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx_1: vec3<f32>;
    var dy_1: vec3<f32>;
    var lod_2: f32;
    var toward_2: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_245: vec4<f32>;
    var param_246: vec2<f32>;
    var param_247: vec3<f32>;
    var param_248: f32;
    var param_249: ImpostorPoint;
    var param_250: vec4<f32>;
    var param_251: vec2<f32>;
    var param_252: vec3<f32>;
    var param_253: f32;
    var param_254: ImpostorPoint;
    var param_255: vec4<f32>;
    var param_256: vec2<f32>;
    var param_257: vec3<f32>;
    var param_258: f32;
    var param_259: ImpostorPoint;
    var share_1: f32;

    let _e315 = unnamed_1.impostorTile;
    let _e320 = unnamed_1.impostorCenter[3u];
    let _e323 = unnamed_1.impostorShape[0u];
    texels = ((_e315.xy * 0.5f) / vec2<f32>(_e320, _e323));
    let _e326 = cardPoint_1;
    let _e327 = dpdx(_e326);
    dx_1 = _e327;
    let _e328 = cardPoint_1;
    let _e329 = dpdy(_e328);
    dy_1 = _e329;
    let _e330 = dx_1;
    let _e331 = dx_1;
    let _e333 = dy_1;
    let _e334 = dy_1;
    let _e341 = texels[0u];
    let _e343 = texels[1u];
    let _e350 = unnamed_1.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e330, _e331), dot(_e333, _e334)), 0.000000000001f))) + log2(max(_e341, _e343))) - 0.5f), 0f, _e350);
    let _e352 = cardEye_1;
    let _e353 = cardPoint_1;
    toward_2 = normalize((_e352 - _e353));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e357 = viewColumns_1[0u];
    let _e359 = viewRows_1[0u];
    let _e361 = view0_1;
    param_245 = _e361;
    param_246 = vec2<f32>(_e357, _e359);
    let _e362 = toward_2;
    param_247 = _e362;
    let _e363 = lod_2;
    param_248 = _e363;
    let _e364 = sum_1;
    param_249 = _e364;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249));
    let _e365 = param_249;
    sum_1 = _e365;
    let _e367 = sum_1.alpha;
    let _e369 = view1_1[3u];
    let _e372 = view2_1[3u];
    if (((_e367 + _e369) + _e372) >= 0.49f) {
        let _e376 = viewColumns_1[1u];
        let _e378 = viewRows_1[1u];
        let _e380 = view1_1;
        param_250 = _e380;
        param_251 = vec2<f32>(_e376, _e378);
        let _e381 = toward_2;
        param_252 = _e381;
        let _e382 = lod_2;
        param_253 = _e382;
        let _e383 = sum_1;
        param_254 = _e383;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_250), (&param_251), (&param_252), (&param_253), (&param_254));
        let _e384 = param_254;
        sum_1 = _e384;
    }
    let _e386 = sum_1.alpha;
    let _e388 = view2_1[3u];
    if ((_e386 + _e388) >= 0.49f) {
        let _e392 = viewColumns_1[2u];
        let _e394 = viewRows_1[2u];
        let _e396 = view2_1;
        param_255 = _e396;
        param_256 = vec2<f32>(_e392, _e394);
        let _e397 = toward_2;
        param_257 = _e397;
        let _e398 = lod_2;
        param_258 = _e398;
        let _e399 = sum_1;
        param_259 = _e399;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_255), (&param_256), (&param_257), (&param_258), (&param_259));
        let _e400 = param_259;
        sum_1 = _e400;
    }
    let _e402 = sum_1.alpha;
    share_1 = (1f / max(_e402, 0.001f));
    let _e406 = sum_1.color;
    let _e407 = share_1;
    (*color) = (_e406 * _e407);
    let _e410 = sum_1.normal;
    (*normal_1) = _e410;
    let _e412 = sum_1.material;
    let _e413 = share_1;
    (*material) = (_e412 * _e413);
    let _e415 = cardPoint_1;
    let _e416 = toward_2;
    let _e418 = sum_1.reach;
    let _e419 = share_1;
    (*point) = (_e415 + (_e416 * (_e418 * _e419)));
    let _e424 = sum_1.alpha;
    return _e424;
}

fn main_1() {
    var facing_1: vec3<f32>;
    var local_22: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec4<f32>;
    var param_263: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;

    snowCover = 0f;
    let _e298 = gl_FragCoord_1;
    let _e301 = unnamed_1.pixelToNdc;
    let _e305 = unnamed_1.pixelToNdc;
    let _e307 = ((_e298.xy * _e301.xy) + _e305.zw);
    let _e310 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e307.x, _e307.y, 1f, _e310);
    let _e315 = unnamed_1.drawMaterial;
    surfaceMode = _e315;
    let _e317 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e317;
    let _e319 = unnamed_1.drawRegion;
    mapRegion = _e319;
    let _e320 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_260), (&param_261), (&param_262), (&param_263));
    let _e321 = param_260;
    albedo[0u] = _e321.x;
    albedo[1u] = _e321.y;
    albedo[2u] = _e321.z;
    let _e328 = param_261;
    facing_1 = _e328;
    let _e329 = param_262;
    bakedMaterial = _e329;
    let _e330 = param_263;
    local_22 = _e330;
    if (_e320 < 0.49f) {
        discard;
    }
    let _e332 = albedo;
    let _e334 = instanceTint_1;
    let _e335 = (_e332.xyz * _e334);
    albedo = vec4<f32>(_e335.x, _e335.y, _e335.z, 1f);
    let _e340 = turn0_1;
    let _e341 = _e340.xyz;
    let _e342 = turn1_1;
    let _e343 = _e342.xyz;
    let _e344 = turn2_1;
    let _e345 = _e344.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e341.x, _e341.y, _e341.z), vec3<f32>(_e343.x, _e343.y, _e343.z), vec3<f32>(_e345.x, _e345.y, _e345.z));
    let _e360 = turn0_1[3u];
    let _e362 = turn1_1[3u];
    let _e364 = turn2_1[3u];
    let _e366 = turn;
    let _e368 = unnamed_1.impostorCenter;
    let _e370 = local_22;
    let _e374 = swayed_1;
    world = ((vec3<f32>(_e360, _e362, _e364) + (_e366 * (_e368.xyz + _e370))) + _e374);
    let _e377 = turn[0];
    let _e379 = turn[0];
    let _e382 = turn[1];
    let _e384 = turn[1];
    let _e387 = turn[2];
    let _e389 = turn[2];
    lengths = vec3<f32>(dot(_e377, _e379), dot(_e382, _e384), dot(_e387, _e389));
    let _e392 = turn;
    let _e393 = facing_1;
    let _e394 = lengths;
    param_264 = (_e392 * (_e393 / max(_e394, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_265 = vec3<f32>(0f, 1f, 0f);
    let _e398 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_264), (&param_265));
    surfaceNormal = _e398;
    let _e399 = physicalColor_u0028_();
    pixel = _e399;
    let _e400 = debugView_u0028_();
    if (_e400 == 0i) {
        let _e402 = softEdge_u0028_();
        let _e404 = pixel[3u];
        pixel[3u] = (_e404 * _e402);
    }
    return;
}

fn contactShadow_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b(p_14: ptr<function, vec3<f32>>, n_16: ptr<function, vec3<f32>>, l_5: ptr<function, vec3<f32>>, dpdx_4: ptr<function, vec3<f32>>, dpdy_4: ptr<function, vec3<f32>>, depthSlope_2: ptr<function, vec2<f32>>) -> f32 {
    var reach_3: f32;
    var size_6: vec2<f32>;
    var origin_2: vec4<f32>;
    var delta_1: vec4<f32>;
    var end: vec4<f32>;
    var screen: vec2<f32>;
    var pixels: f32;
    var weight_2: f32;
    var plane_12: vec3<f32>;
    var area: f32;
    var local_23: vec3<f32>;
    var clearance: f32;
    var start_1: vec4<f32>;
    var k_3: i32;
    var t_3: f32;
    var clip_4: vec4<f32>;
    var ndc_6: vec3<f32>;
    var uv_8: vec2<f32>;
    var center_2: vec2<f32>;
    var d_10: f32;
    var offset_13: vec2<f32>;
    var expected: f32;
    var hit_2: vec4<f32>;
    var q_15: vec3<f32>;
    var gap_2: f32;
    var phi_1353_: bool;
    var phi_1399_: bool;
    var phi_1531_: bool;
    var phi_1538_: bool;

    let _e321 = unnamed.cascadeSettings[2u];
    reach_3 = _e321;
    let _e322 = reach_3;
    let _e324 = (NO_CONTACT_SHADOWS || (_e322 <= 0f));
    phi_1353_ = _e324;
    if !(_e324) {
        let _e326 = (*n_16);
        let _e327 = (*l_5);
        phi_1353_ = (dot(_e326, _e327) <= 0f);
    }
    let _e331 = phi_1353_;
    if _e331 {
        return 1f;
    }
    let _e332 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e332));
    let _e336 = unnamed.cameraViewProjection;
    let _e337 = (*p_14);
    origin_2 = (_e336 * vec4<f32>(_e337.x, _e337.y, _e337.z, 1f));
    let _e344 = unnamed.cameraViewProjection;
    let _e345 = (*l_5);
    let _e346 = reach_3;
    let _e347 = (_e345 * _e346);
    delta_1 = (_e344 * vec4<f32>(_e347.x, _e347.y, _e347.z, 0f));
    let _e353 = origin_2;
    let _e354 = delta_1;
    end = (_e353 + _e354);
    let _e357 = origin_2[3u];
    let _e358 = (_e357 <= 0f);
    phi_1399_ = _e358;
    if !(_e358) {
        let _e361 = end[3u];
        phi_1399_ = (_e361 <= 0f);
    }
    let _e364 = phi_1399_;
    if _e364 {
        return 1f;
    }
    let _e365 = origin_2;
    let _e368 = origin_2[3u];
    screen = (_e365.xy / vec2(_e368));
    let _e371 = end;
    let _e374 = end[3u];
    let _e377 = screen;
    let _e379 = size_6;
    pixels = length((((_e371.xy / vec2(_e374)) - _e377) * (_e379 * 0.5f)));
    let _e383 = pixels;
    if (_e383 <= 1f) {
        return 1f;
    }
    let _e385 = pixels;
    weight_2 = smoothstep(1f, 4f, _e385);
    let _e387 = (*dpdx_4);
    let _e388 = (*dpdy_4);
    plane_12 = cross(_e387, _e388);
    let _e390 = plane_12;
    let _e391 = plane_12;
    area = dot(_e390, _e391);
    let _e393 = area;
    if (_e393 > 0.00000000000000000001f) {
        let _e395 = plane_12;
        let _e396 = area;
        local_23 = (_e395 * inverseSqrt(_e396));
    } else {
        let _e399 = (*n_16);
        local_23 = _e399;
    }
    let _e400 = local_23;
    plane_12 = _e400;
    let _e401 = plane_12;
    let _e402 = (*l_5);
    if (dot(_e401, _e402) < 0f) {
        let _e405 = plane_12;
        plane_12 = -(_e405);
    }
    let _e407 = reach_3;
    let _e409 = (*dpdx_4);
    let _e411 = (*dpdy_4);
    clearance = max((0.01f * _e407), (0.1f * min(length(_e409), length(_e411))));
    let _e416 = origin_2;
    let _e418 = unnamed.cameraViewProjection;
    let _e419 = plane_12;
    let _e420 = reach_3;
    let _e422 = (_e419 * (0.02f * _e420));
    start_1 = (_e416 + (_e418 * vec4<f32>(_e422.x, _e422.y, _e422.z, 0f)));
    k_3 = 1i;
    loop {
        let _e429 = k_3;
        if (_e429 <= 8i) {
            let _e431 = k_3;
            t_3 = (f32(_e431) / 8f);
            let _e434 = start_1;
            let _e435 = delta_1;
            let _e436 = t_3;
            clip_4 = (_e434 + (_e435 * _e436));
            let _e440 = clip_4[3u];
            if (_e440 <= 0f) {
                break;
            }
            let _e442 = clip_4;
            let _e445 = clip_4[3u];
            ndc_6 = (_e442.xyz / vec3(_e445));
            let _e448 = ndc_6;
            let _e452 = any((abs(_e448.xy) > vec2<f32>(1f, 1f)));
            phi_1531_ = _e452;
            if !(_e452) {
                let _e455 = ndc_6[2u];
                phi_1531_ = (_e455 < 0f);
            }
            let _e458 = phi_1531_;
            phi_1538_ = _e458;
            if !(_e458) {
                let _e461 = ndc_6[2u];
                phi_1538_ = (_e461 > 1f);
            }
            let _e464 = phi_1538_;
            if _e464 {
                break;
            }
            let _e465 = ndc_6;
            let _e470 = size_6;
            let _e472 = size_6;
            let _e479 = size_6;
            uv_8 = ((floor(clamp((((_e465.xy * 0.5f) + vec2(0.5f)) * _e470), vec2<f32>(0f, 0f), (_e472 - vec2(1f)))) + vec2(0.5f)) / _e479);
            let _e481 = uv_8;
            center_2 = ((_e481 * 2f) - vec2(1f));
            let _e486 = uv_8[1u];
            uv_8[1u] = (1f - _e486);
            let _e489 = uv_8;
            let _e490 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e489, 0f);
            d_10 = _e490.x;
            let _e492 = d_10;
            let _e494 = ndc_6[2u];
            if (_e492 >= _e494) {
                continue;
            }
            let _e496 = uv_8;
            let _e497 = size_6;
            let _e499 = gl_FragCoord_1;
            offset_13 = ((_e496 * _e497) - _e499.xy);
            let _e503 = gl_FragCoord_1[2u];
            let _e504 = (*depthSlope_2);
            let _e505 = offset_13;
            expected = (_e503 + dot(_e504, _e505));
            let _e508 = d_10;
            let _e509 = expected;
            let _e513 = offset_13[0u];
            let _e517 = offset_13[1u];
            if (abs((_e508 - _e509)) <= (0.0000004f * ((1f + abs(_e513)) + abs(_e517)))) {
                continue;
            }
            let _e523 = unnamed.cameraInverse;
            let _e524 = center_2;
            let _e525 = d_10;
            hit_2 = (_e523 * vec4<f32>(_e524.x, _e524.y, _e525, 1f));
            let _e531 = hit_2[3u];
            let _e532 = hit_2;
            let _e535 = (_e532.xyz / vec3(_e531));
            hit_2[0u] = _e535.x;
            hit_2[1u] = _e535.y;
            hit_2[2u] = _e535.z;
            let _e542 = hit_2;
            let _e544 = (*p_14);
            let _e546 = plane_12;
            let _e548 = clearance;
            if (dot((_e542.xyz - _e544), _e546) <= _e548) {
                continue;
            }
            let _e550 = (*p_14);
            let _e551 = plane_12;
            let _e553 = (*l_5);
            let _e554 = t_3;
            let _e557 = reach_3;
            q_15 = (_e550 + (((_e551 * 0.02f) + (_e553 * _e554)) * _e557));
            let _e561 = unnamed_1.camera;
            let _e563 = q_15;
            let _e566 = unnamed_1.camera;
            let _e568 = hit_2;
            gap_2 = (distance(_e561.xyz, _e563) - distance(_e566.xyz, _e568.xyz));
            let _e572 = gap_2;
            let _e573 = reach_3;
            let _e576 = gap_2;
            let _e577 = reach_3;
            if ((_e572 > (0.01f * _e573)) && (_e576 < _e577)) {
                let _e580 = k_3;
                let _e584 = weight_2;
                return mix(1f, (f32((_e580 - 1i)) / 8f), _e584);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e586 = k_3;
            k_3 = (_e586 + 1i);
        }
    }
    return 1f;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>, @location(1) cardWorld: vec3<f32>, @location(0) @interpolate(flat) instanceTint: vec3<f32>, @location(3) @interpolate(flat) turn0_: vec4<f32>, @location(4) @interpolate(flat) turn1_: vec4<f32>, @location(5) @interpolate(flat) turn2_: vec4<f32>, @location(2) swayed: vec3<f32>, @location(6) cardPoint: vec3<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec3<f32>, @location(12) @interpolate(flat) viewRows: vec3<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    cardWorld_1 = cardWorld;
    instanceTint_1 = instanceTint;
    turn0_1 = turn0_;
    turn1_1 = turn1_;
    turn2_1 = turn2_;
    swayed_1 = swayed;
    cardPoint_1 = cardPoint;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    viewColumns_1 = viewColumns;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
    let _e29 = pixel;
    return _e29;
}
