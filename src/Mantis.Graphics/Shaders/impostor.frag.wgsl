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

    let _e302 = screenPosition[3u];
    reach = _e302;
    let _e303 = reach;
    if (_e303 <= 0f) {
        return 1f;
    }
    let _e305 = screenPosition;
    let _e308 = screenPosition[2u];
    ndc = (_e305.xy / vec2(_e308));
    let _e311 = ndc;
    uv = ((_e311 * 0.5f) + vec2(0.5f));
    let _e316 = uv[1u];
    uv[1u] = (1f - _e316);
    let _e319 = uv;
    let _e320 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e319, 0f);
    d = _e320.x;
    let _e322 = d;
    if (_e322 >= 0.9999998f) {
        return 1f;
    }
    let _e325 = unnamed.cameraInverse;
    let _e326 = ndc;
    let _e327 = d;
    hit = (_e325 * vec4<f32>(_e326.x, _e326.y, _e327, 1f));
    let _e333 = hit[3u];
    let _e334 = hit;
    let _e337 = (_e334.xyz / vec3(_e333));
    hit[0u] = _e337.x;
    hit[1u] = _e337.y;
    hit[2u] = _e337.z;
    let _e344 = hit;
    let _e346 = world;
    behind = (_e344.xyz - _e346);
    let _e348 = behind;
    let _e349 = world;
    let _e351 = unnamed_1.camera;
    if (dot(_e348, (_e349 - _e351.xyz)) > 0f) {
        let _e356 = behind;
        local = length(_e356);
    } else {
        local = 0f;
    }
    let _e358 = local;
    gap = _e358;
    let _e359 = reach;
    let _e360 = gap;
    return smoothstep(0f, _e359, _e360);
}

fn debugView_u0028_() -> i32 {
    if NO_DEBUG_VIEWS {
        return 0i;
    }
    let _e294 = surfaceMode[3u];
    return i32(_e294);
}

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e294 = (*c);
    (*c) = clamp(_e294, vec3(0f), vec3(1f));
    let _e298 = (*c);
    let _e303 = (*c);
    let _e305 = (*c);
    return select(((pow(_e298, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e303 * 12.92f), (_e305 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn srgbToLinear_u0028_vf3_u003b(c_1: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e294 = (*c_1);
    let _e300 = (*c_1);
    let _e303 = (*c_1);
    return select(pow(((_e294 + vec3(0.055f)) / vec3(1.055f)), vec3<f32>(2.4f, 2.4f, 2.4f)), (_e300 / vec3(12.92f)), (_e303 <= vec3<f32>(0.04045f, 0.04045f, 0.04045f)));
}

fn hazeGlow_u0028_f1_u003b(light: ptr<function, f32>) -> vec3<f32> {
    let _e296 = unnamed.hazeColors[1i];
    let _e298 = (*light);
    let _e301 = (*light);
    return (_e296.xyz * ((0.42f * pow(_e298, 38f)) + (0.29f * pow(_e301, 7f))));
}

fn hazeColor_u0028_f1_u003b(light_1: ptr<function, f32>) -> vec3<f32> {
    var away: f32;
    var local_1: f32;

    let _e297 = unnamed_1.sun;
    let _e300 = unnamed_1.sun;
    if (dot(_e297.xyz, _e300.xyz) > 0.00000000000000000001f) {
        let _e304 = (*light_1);
        local_1 = (0.74f * (1f - pow(_e304, 4f)));
    } else {
        local_1 = 0f;
    }
    let _e308 = local_1;
    away = _e308;
    let _e310 = unnamed_1.fog;
    let _e314 = unnamed.hazeColors[0i];
    let _e316 = away;
    return mix(_e310.xyz, _e314.xyz, vec3(_e316));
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

    let _e304 = unnamed_1.fog[3u];
    if (_e304 <= 0f) {
        let _e306 = (*c_2);
        return _e306;
    }
    let _e307 = world;
    let _e309 = unnamed_1.camera;
    path = (_e307 - _e309.xyz);
    let _e312 = path;
    dist = length(_e312);
    let _e314 = path;
    let _e315 = dist;
    let _e320 = unnamed_1.sun;
    light_2 = max(0f, dot((_e314 / vec3(max(_e315, 0.001f))), _e320.xyz));
    let _e326 = unnamed_1.fog[3u];
    let _e328 = dist;
    let _e333 = world[1u];
    air = (1f - exp(((-(_e326) * max(0f, (_e328 - 3f))) * (0.86f + (0.14f * clamp((1f - (_e333 * 0.05f)), 0f, 1f))))));
    let _e342 = light_2;
    param = _e342;
    let _e343 = hazeColor_u0028_f1_u003b((&param));
    let _e344 = light_2;
    param_1 = _e344;
    let _e345 = hazeGlow_u0028_f1_u003b((&param_1));
    airColor = (_e343 + _e345);
    let _e347 = (*c_2);
    let _e348 = airColor;
    param_2 = _e348;
    let _e349 = srgbToLinear_u0028_vf3_u003b((&param_2));
    let _e350 = air;
    return mix(_e347, _e349, vec3(_e350));
}

fn debugDraw_u0028_() -> i32 {
    let _e294 = surfaceMode[2u];
    return i32(_e294);
}

fn debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b(view: ptr<function, i32>, base: ptr<function, vec3<f32>>, n: ptr<function, vec3<f32>>, roughness: ptr<function, f32>, direct: ptr<function, vec3<f32>>, indirect: ptr<function, vec3<f32>>, reflection: ptr<function, vec3<f32>>, shadow: ptr<function, f32>) -> vec4<f32> {
    var c_3: vec3<f32>;
    var param_3: vec3<f32>;
    var id: u32;
    var param_4: vec3<f32>;
    var param_5: vec3<f32>;
    var param_6: vec3<f32>;

    c_3 = vec3<f32>(0f, 0f, 0f);
    let _e307 = (*view);
    if (_e307 == 1i) {
        let _e309 = (*base);
        param_3 = _e309;
        let _e310 = linearToSrgb_u0028_vf3_u003b((&param_3));
        c_3 = _e310;
    } else {
        let _e311 = (*view);
        if (_e311 == 2i) {
            let _e313 = (*n);
            c_3 = clamp(((_e313 * 0.5f) + vec3(0.5f)), vec3(0f), vec3(1f));
        } else {
            let _e320 = (*view);
            if (_e320 == 3i) {
                let _e322 = (*roughness);
                c_3 = vec3(_e322);
            } else {
                let _e324 = (*view);
                if (_e324 == 4i) {
                    let _e326 = world;
                    let _e328 = unnamed_1.camera;
                    c_3 = vec3(clamp((1f - (log2((1f + distance(_e326, _e328.xyz))) / 10.001409f)), 0f, 1f));
                } else {
                    let _e337 = (*view);
                    if (_e337 == 5i) {
                        let _e339 = debugDraw_u0028_();
                        id = ((bitcast<u32>((_e339 + 1i)) * 10368889u) & 16777215u);
                        let _e344 = id;
                        let _e348 = id;
                        let _e353 = id;
                        c_3 = (vec3<f32>(f32((_e344 >> u32(16i))), f32(((_e348 >> u32(8i)) & 255u)), f32((_e353 & 255u))) / vec3(255f));
                    } else {
                        let _e359 = (*view);
                        if (_e359 == 6i) {
                            let _e361 = (*direct);
                            param_4 = _e361;
                            let _e362 = linearToSrgb_u0028_vf3_u003b((&param_4));
                            c_3 = _e362;
                        } else {
                            let _e363 = (*view);
                            if (_e363 == 7i) {
                                let _e365 = (*indirect);
                                param_5 = _e365;
                                let _e366 = linearToSrgb_u0028_vf3_u003b((&param_5));
                                c_3 = _e366;
                            } else {
                                let _e367 = (*view);
                                if (_e367 == 8i) {
                                    let _e369 = (*reflection);
                                    param_6 = _e369;
                                    let _e370 = linearToSrgb_u0028_vf3_u003b((&param_6));
                                    c_3 = _e370;
                                } else {
                                    let _e371 = (*view);
                                    if (_e371 == 9i) {
                                        let _e373 = (*shadow);
                                        c_3 = vec3(_e373);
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
    let _e375 = c_3;
    return vec4<f32>(_e375.x, _e375.y, _e375.z, 1f);
}

fn rainHeight_u0028_vi2_u003b_i1_u003b(at: ptr<function, vec2<i32>>, layer: ptr<function, i32>) -> f32 {
    var side: i32;

    let _e299 = unnamed.rainMap[2i][1u];
    side = i32(_e299);
    let _e301 = side;
    let _e303 = (*at);
    (*at) = (_e303 & vec2((_e301 - 1i)));
    let _e306 = (*layer);
    let _e307 = side;
    let _e313 = (*at)[0u];
    let _e318 = (*at)[1u];
    let _e320 = textureLoad(localLightDataTexture, vec2<i32>(((256i + (_e306 * (_e307 >> u32(2i)))) + (_e313 >> u32(2i))), _e318), 0i);
    let _e322 = (*at)[0u];
    let _e323 = (_e322 & 3i);
    return select(select(select(_e320[0i], _e320[1i], (1i == _e323)), _e320[2i], (2i == _e323)), _e320[3i], (3i == _e323));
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

    let _e314 = (*layer_1);
    if (_e314 == 0i) {
        let _e319 = unnamed.rainMap[2i][2u];
        local_2 = _e319;
    } else {
        let _e323 = unnamed.rainMap[2i][3u];
        local_2 = _e323;
    }
    let _e324 = local_2;
    if (_e324 < 0.5f) {
        return 0f;
    }
    let _e326 = (*layer_1);
    let _e329 = unnamed.rainMap[_e326];
    window = _e329;
    let _e330 = (*p);
    let _e332 = window;
    let _e335 = (*p)[1u];
    let _e341 = unnamed.rainMap[2i][0u];
    let _e344 = (*n_1);
    at_1 = ((((_e330.xz + (_e332.zw * _e335)) / vec2(_e341)) + (_e344.xz * 1.5f)) - vec2(0.5f));
    let _e351 = (*p)[1u];
    let _e355 = unnamed.rainMap[2i][0u];
    let _e358 = (*n_1)[1u];
    height = (_e351 + ((1.5f * _e355) * _e358));
    let _e361 = at_1;
    first = floor(_e361);
    let _e363 = first;
    let _e364 = window;
    inside = (_e363 - _e364.xy);
    let _e367 = inside;
    let _e369 = any((_e367 < vec2<f32>(0f, 0f)));
    phi_2300_ = _e369;
    if !(_e369) {
        let _e371 = inside;
        let _e375 = unnamed.rainMap[2i][1u];
        phi_2300_ = any((_e371 >= vec2((_e375 - 1f))));
    }
    let _e381 = phi_2300_;
    if _e381 {
        return 0f;
    }
    let _e382 = first;
    texel = vec2<i32>(_e382);
    let _e384 = at_1;
    let _e385 = first;
    f = (_e384 - _e385);
    let _e387 = texel;
    param_7 = _e387;
    let _e388 = (*layer_1);
    param_8 = _e388;
    let _e389 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_7), (&param_8));
    let _e390 = texel;
    param_9 = (_e390 + vec2<i32>(1i, 0i));
    let _e392 = (*layer_1);
    param_10 = _e392;
    let _e393 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_9), (&param_10));
    let _e394 = texel;
    param_11 = (_e394 + vec2<i32>(0i, 1i));
    let _e396 = (*layer_1);
    param_12 = _e396;
    let _e397 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_11), (&param_12));
    let _e398 = texel;
    param_13 = (_e398 + vec2<i32>(1i, 1i));
    let _e400 = (*layer_1);
    param_14 = _e400;
    let _e401 = rainHeight_u0028_vi2_u003b_i1_u003b((&param_13), (&param_14));
    above = vec4<f32>(_e389, _e393, _e397, _e401);
    let _e403 = above;
    let _e404 = height;
    covered = select(vec4<f32>(0f, 0f, 0f, 0f), vec4<f32>(1f, 1f, 1f, 1f), (_e403 > vec4(_e404)));
    let _e409 = covered[0u];
    let _e411 = covered[1u];
    let _e413 = f[0u];
    let _e416 = covered[2u];
    let _e418 = covered[3u];
    let _e420 = f[0u];
    let _e423 = f[1u];
    return mix(mix(_e409, _e411, _e413), mix(_e416, _e418, _e420), _e423);
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_3: vec3<f32>;

    let _e297 = (*v);
    let _e298 = (*v);
    length2_ = dot(_e297, _e298);
    let _e300 = length2_;
    if (_e300 > 0.00000000000000000001f) {
        let _e302 = (*v);
        let _e303 = length2_;
        local_3 = (_e302 * inverseSqrt(_e303));
    } else {
        let _e306 = (*fallback);
        local_3 = _e306;
    }
    let _e307 = local_3;
    return _e307;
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

    let _e307 = unnamed.weatherData[1i][3u];
    count = i32(_e307);
    let _e311 = unnamed.weatherData[2i];
    let _e316 = unnamed.weatherData[3i][3u];
    slant = (_e311.xy / vec2(max(_e316, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e320 = i;
        if (_e320 < 8i) {
            let _e322 = i;
            let _e323 = count;
            if (_e322 >= _e323) {
                break;
            }
            let _e325 = i;
            let _e330 = unnamed.weatherData[(4i + (2i * _e325))];
            lo = _e330.xyz;
            let _e332 = i;
            let _e337 = unnamed.weatherData[(5i + (2i * _e332))];
            hi = _e337.xyz;
            let _e340 = lo[1u];
            let _e342 = (*p_1)[1u];
            h = (_e340 - _e342);
            let _e344 = h;
            if (_e344 < 0f) {
                continue;
            }
            let _e346 = (*p_1);
            let _e348 = slant;
            let _e349 = h;
            q = (_e346.xz - (_e348 * _e349));
            let _e353 = q[0u];
            let _e355 = lo[0u];
            let _e358 = hi[0u];
            let _e360 = q[0u];
            let _e364 = q[1u];
            let _e366 = lo[2u];
            let _e369 = hi[2u];
            let _e371 = q[1u];
            inside_1 = min(min((_e353 - _e355), (_e358 - _e360)), min((_e364 - _e366), (_e369 - _e371)));
            let _e375 = h;
            edge = (0.08f + (0.03f * _e375));
            let _e378 = cover;
            let _e379 = edge;
            let _e381 = edge;
            let _e382 = inside_1;
            cover = max(_e378, smoothstep(-(_e379), _e381, _e382));
            continue;
        } else {
            break;
        }
        continuing {
            let _e385 = i;
            i = (_e385 + 1i);
        }
    }
    let _e387 = cover;
    return _e387;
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

    let _e309 = unnamed.weatherData[1i][2u];
    flash = _e309;
    let _e310 = flash;
    if (NO_WEATHER || (_e310 <= 0f)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e313 = world;
    param_15 = _e313;
    let _e314 = shelterCover_u0028_vf3_u003b((&param_15));
    let _e315 = surfaceNormal;
    param_16 = _e315;
    param_17 = vec3<f32>(0f, 1f, 0f);
    let _e316 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_16), (&param_17));
    let _e317 = world;
    param_18 = _e317;
    param_19 = _e316;
    param_20 = 0i;
    let _e318 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_18), (&param_19), (&param_20));
    cover_1 = max(_e314, _e318);
    let _e320 = cover_1;
    open = (1f - (0.75f * _e320));
    let _e323 = flash;
    let _e324 = open;
    let _e328 = unnamed.weatherData[3i];
    let _e331 = (*base_1);
    let _e333 = (*metallic);
    let _e336 = (*ao);
    let _e339 = (*n_2)[1u];
    return (((((_e328.xyz * (_e323 * _e324)) * _e331) * (1f - _e333)) * _e336) * (0.35f + (0.65f * max(_e339, 0f))));
}

fn innerTile_u0028_vf2_u003b_f1_u003b(uv_1: ptr<function, vec2<f32>>, pitch: ptr<function, f32>) -> vec2<f32> {
    let _e295 = (*uv_1);
    let _e296 = (*pitch);
    let _e301 = (*pitch);
    return ((vec2(1f) + (_e295 * (_e296 - 2f))) / vec2(_e301));
}

fn pointFace_u0028_vf3_u003b(ray: ptr<function, vec3<f32>>) -> i32 {
    var a: vec3<f32>;
    var phi_2834_: bool;

    let _e295 = (*ray);
    a = abs(_e295);
    let _e298 = a[0u];
    let _e300 = a[1u];
    let _e301 = (_e298 >= _e300);
    phi_2834_ = _e301;
    if _e301 {
        let _e303 = a[0u];
        let _e305 = a[2u];
        phi_2834_ = (_e303 >= _e305);
    }
    let _e308 = phi_2834_;
    if _e308 {
        let _e310 = (*ray)[0u];
        return select(1i, 0i, (_e310 >= 0f));
    }
    let _e314 = a[1u];
    let _e316 = a[2u];
    if (_e314 >= _e316) {
        let _e319 = (*ray)[1u];
        return select(3i, 2i, (_e319 >= 0f));
    }
    let _e323 = (*ray)[2u];
    return select(5i, 4i, (_e323 >= 0f));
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

    let _e303 = (*d_1);
    param_21 = _e303;
    let _e304 = pointFace_u0028_vf3_u003b((&param_21));
    face = _e304;
    let _e305 = face;
    if (_e305 < 2i) {
        let _e307 = face;
        if (_e307 == 0i) {
            let _e310 = (*d_1)[2u];
            local_4 = -(_e310);
        } else {
            let _e313 = (*d_1)[2u];
            local_4 = _e313;
        }
        let _e314 = local_4;
        let _e316 = (*d_1)[1u];
        let _e320 = (*d_1)[0u];
        st = (vec2<f32>(_e314, -(_e316)) / vec2(abs(_e320)));
    } else {
        let _e324 = face;
        if (_e324 < 4i) {
            let _e327 = (*d_1)[0u];
            let _e328 = face;
            if (_e328 == 2i) {
                let _e331 = (*d_1)[2u];
                local_5 = _e331;
            } else {
                let _e333 = (*d_1)[2u];
                local_5 = -(_e333);
            }
            let _e335 = local_5;
            let _e338 = (*d_1)[1u];
            st = (vec2<f32>(_e327, _e335) / vec2(abs(_e338)));
        } else {
            let _e342 = face;
            if (_e342 == 4i) {
                let _e345 = (*d_1)[0u];
                local_6 = _e345;
            } else {
                let _e347 = (*d_1)[0u];
                local_6 = -(_e347);
            }
            let _e349 = local_6;
            let _e351 = (*d_1)[1u];
            let _e355 = (*d_1)[2u];
            st = (vec2<f32>(_e349, -(_e351)) / vec2(abs(_e355)));
        }
    }
    let _e359 = face;
    let _e362 = st;
    param_22 = ((_e362 * 0.5f) + vec2(0.5f));
    let _e366 = (*pitch_1);
    param_23 = _e366;
    let _e367 = innerTile_u0028_vf2_u003b_f1_u003b((&param_22), (&param_23));
    return (vec2<f32>(f32(_e359), 0f) + _e367);
}

fn environmentFace_u0028_vf3_u003b_f1_u003b(direction: ptr<function, vec3<f32>>, pitch_2: ptr<function, f32>) -> vec2<f32> {
    var c_4: f32;
    var s: f32;
    var param_24: vec3<f32>;
    var param_25: f32;

    let _e302 = unnamed.localLights[0i][2u];
    c_4 = _e302;
    let _e306 = unnamed.localLights[0i][3u];
    s = _e306;
    let _e307 = c_4;
    let _e309 = (*direction)[0u];
    let _e311 = s;
    let _e313 = (*direction)[2u];
    let _e317 = (*direction)[1u];
    let _e318 = s;
    let _e320 = (*direction)[0u];
    let _e322 = c_4;
    let _e324 = (*direction)[2u];
    param_24 = vec3<f32>(((_e307 * _e309) - (_e311 * _e313)), _e317, ((_e318 * _e320) + (_e322 * _e324)));
    let _e328 = (*pitch_2);
    param_25 = _e328;
    let _e329 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_24), (&param_25));
    return _e329;
}

fn layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b(face_1: ptr<function, vec2<f32>>, layer_2: ptr<function, f32>, grid: ptr<function, vec2<f32>>) -> vec3<f32> {
    let _e296 = (*face_1);
    let _e297 = (*layer_2);
    let _e302 = (*grid);
    let _e304 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e296 + vec2<f32>(0f, (6f + (8f * _e297)))) / _e302), 0f);
    return _e304.xyz;
}

fn layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b(face_2: ptr<function, vec2<f32>>, layer_3: ptr<function, f32>, roughness_1: ptr<function, f32>, grid_1: ptr<function, vec2<f32>>) -> vec3<f32> {
    var row: f32;
    var lo_1: vec2<f32>;
    var hi_1: vec2<f32>;

    let _e300 = (*roughness_1);
    row = (_e300 * 5f);
    let _e302 = (*face_2);
    let _e303 = row;
    let _e305 = (*layer_3);
    lo_1 = (_e302 + vec2<f32>(0f, (floor(_e303) + (8f * _e305))));
    let _e310 = (*face_2);
    let _e311 = row;
    let _e313 = (*layer_3);
    hi_1 = (_e310 + vec2<f32>(0f, (ceil(_e311) + (8f * _e313))));
    let _e318 = lo_1;
    let _e319 = (*grid_1);
    let _e321 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e318 / _e319), 0f);
    let _e323 = hi_1;
    let _e324 = (*grid_1);
    let _e326 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e323 / _e324), 0f);
    let _e328 = row;
    return mix(_e321.xyz, _e326.xyz, vec3(fract(_e328)));
}

fn probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b(i_1: ptr<function, i32>, p_2: ptr<function, vec3<f32>>, r: ptr<function, vec3<f32>>) -> vec3<f32> {
    var center: vec3<f32>;
    var extents: vec3<f32>;
    var low: vec3<f32>;
    var high: vec3<f32>;
    var t: f32;
    var axis: i32;
    var local_7: vec3<f32>;

    let _e303 = (*i_1);
    let _e308 = unnamed.reflectionData[(4i + (2i * _e303))];
    center = _e308.xyz;
    let _e310 = (*i_1);
    let _e315 = unnamed.reflectionData[(5i + (2i * _e310))];
    extents = _e315.xyz;
    let _e317 = center;
    let _e318 = extents;
    let _e320 = (*p_2);
    low = ((_e317 - _e318) - _e320);
    let _e322 = center;
    let _e323 = extents;
    let _e325 = (*p_2);
    high = ((_e322 + _e323) - _e325);
    t = 1000000000000000000000000000000f;
    axis = 0i;
    loop {
        let _e327 = axis;
        if (_e327 < 3i) {
            let _e329 = axis;
            let _e331 = (*r)[_e329];
            if (abs(_e331) >= 0.000001f) {
                let _e334 = t;
                let _e335 = axis;
                let _e337 = low[_e335];
                let _e338 = axis;
                let _e340 = (*r)[_e338];
                let _e342 = axis;
                let _e344 = high[_e342];
                let _e345 = axis;
                let _e347 = (*r)[_e345];
                t = min(_e334, max((_e337 / _e340), (_e344 / _e347)));
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e351 = axis;
            axis = (_e351 + 1i);
        }
    }
    let _e353 = t;
    if (_e353 < 100000000000000000000000000000f) {
        let _e355 = (*p_2);
        let _e356 = (*r);
        let _e357 = t;
        let _e361 = center;
        local_7 = ((_e355 + (_e356 * max(_e357, 0f))) - _e361);
    } else {
        let _e363 = (*r);
        local_7 = _e363;
    }
    let _e364 = local_7;
    return _e364;
}

fn probeWeight_u0028_i1_u003b_vf3_u003b(i_2: ptr<function, i32>, p_3: ptr<function, vec3<f32>>) -> f32 {
    var shape: vec4<f32>;
    var size: vec4<f32>;
    var inside_2: vec3<f32>;
    var margin: f32;
    var local_8: f32;

    let _e300 = (*i_2);
    let _e305 = unnamed.reflectionData[(4i + (2i * _e300))];
    shape = _e305;
    let _e306 = (*i_2);
    let _e311 = unnamed.reflectionData[(5i + (2i * _e306))];
    size = _e311;
    let _e312 = size;
    let _e314 = (*p_3);
    let _e315 = shape;
    inside_2 = (_e312.xyz - abs((_e314 - _e315.xyz)));
    let _e321 = inside_2[0u];
    let _e323 = inside_2[1u];
    let _e325 = inside_2[2u];
    margin = min(_e321, min(_e323, _e325));
    let _e328 = margin;
    if (_e328 <= 0f) {
        return 0f;
    }
    let _e331 = shape[3u];
    if (_e331 > 0f) {
        let _e333 = margin;
        let _e335 = shape[3u];
        local_8 = min((_e333 / _e335), 1f);
    } else {
        local_8 = 1f;
    }
    let _e338 = local_8;
    return _e338;
}

fn bakedTexel_u0028_i1_u003b_i1_u003b(x: ptr<function, i32>, y: ptr<function, i32>) -> vec4<f32> {
    let _e297 = unnamed.bakedLight[0i];
    let _e300 = (*x);
    let _e301 = (*y);
    let _e304 = textureLoad(environmentMapTexture, (vec2<i32>(_e297.xy) + vec2<i32>(_e300, _e301)), 0i);
    return _e304;
}

fn octahedral_u0028_vf3_u003b(d_2: ptr<function, vec3<f32>>) -> vec2<f32> {
    var a_1: vec3<f32>;
    var p_4: vec2<f32>;

    let _e296 = (*d_2);
    a_1 = abs(_e296);
    let _e298 = (*d_2);
    let _e301 = a_1[0u];
    let _e303 = a_1[1u];
    let _e306 = a_1[2u];
    p_4 = (_e298.xy / vec2(((_e301 + _e303) + _e306)));
    let _e311 = (*d_2)[2u];
    if (_e311 < 0f) {
        let _e313 = p_4;
        let _e319 = p_4[0u];
        let _e323 = p_4[1u];
        p_4 = ((vec2(1f) - abs(_e313.yx)) * vec2<f32>(select(-1f, 1f, (_e319 >= 0f)), select(-1f, 1f, (_e323 >= 0f))));
    }
    let _e328 = p_4;
    return ((_e328 * 0.5f) + vec2(0.5f));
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

    let _e341 = unnamed.bakedLight[3i];
    count_1 = vec3<i32>(_e341.xyz);
    let _e345 = count_1[0u];
    if (_e345 < 1i) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e349 = unnamed.bakedLight[2i];
    spacing = _e349.xyz;
    let _e351 = count_1;
    last = vec3<f32>((_e351 - vec3(1i)));
    let _e355 = world;
    let _e358 = unnamed.bakedLight[1i];
    let _e361 = spacing;
    cell = ((_e355 - _e358.xyz) / _e361);
    let _e363 = cell;
    let _e365 = cell;
    let _e366 = last;
    beyond = max(max(-(_e363), (_e365 - _e366)), vec3<f32>(0f, 0f, 0f));
    let _e371 = beyond[0u];
    let _e373 = beyond[1u];
    let _e375 = beyond[2u];
    inside_3 = min((2f - (2f * max(_e371, max(_e373, _e375)))), 1f);
    let _e381 = inside_3;
    if (_e381 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e384 = spacing[0u];
    let _e386 = spacing[1u];
    let _e388 = spacing[2u];
    nearest = min(_e384, min(_e386, _e388));
    let _e391 = world;
    let _e392 = (*n_3);
    let _e394 = (*v_1);
    let _e398 = nearest;
    from_ = (_e391 + ((((_e392 * 0.6f) + (_e394 * 0.4f)) * 0.25f) * _e398));
    let _e401 = cell;
    let _e403 = last;
    low_1 = vec3<i32>(clamp(floor(_e401), vec3<f32>(0f, 0f, 0f), _e403));
    let _e406 = cell;
    let _e407 = low_1;
    part = clamp((_e406 - vec3<f32>(_e407)), vec3<f32>(0f, 0f, 0f), vec3<f32>(1f, 1f, 1f));
    let _e414 = unnamed.bakedLight[0i][2u];
    columns = (i32(_e414) / 8i);
    let _e417 = (*n_3);
    across = vec4<f32>(1f, _e417.x, _e417.y, _e417.z);
    light_3 = vec3<f32>(0f, 0f, 0f);
    total = 0f;
    i_3 = 0i;
    loop {
        let _e422 = i_3;
        if (_e422 < 8i) {
            let _e424 = i_3;
            let _e426 = i_3;
            let _e430 = i_3;
            corner = vec3<i32>((_e424 & 1i), ((_e426 >> u32(1i)) & 1i), (_e430 >> u32(2i)));
            let _e434 = part;
            let _e437 = part;
            let _e438 = corner;
            share = mix((vec3(1f) - _e434), _e437, vec3<f32>(_e438));
            let _e442 = share[0u];
            let _e444 = share[1u];
            let _e447 = share[2u];
            weight = ((_e442 * _e444) * _e447);
            let _e449 = weight;
            if (_e449 < 0.0001f) {
                continue;
            }
            let _e451 = low_1;
            let _e452 = corner;
            let _e454 = count_1;
            at_2 = min((_e451 + _e452), (_e454 - vec3(1i)));
            let _e459 = at_2[2u];
            let _e461 = count_1[1u];
            let _e464 = at_2[1u];
            let _e467 = count_1[0u];
            let _e470 = at_2[0u];
            index = ((((_e459 * _e461) + _e464) * _e467) + _e470);
            let _e472 = index;
            let _e473 = columns;
            x_1 = ((_e472 - (i32(floor((f32(_e472) / f32(_e473)))) * _e473)) * 8i);
            let _e485 = unnamed.bakedLight[1i][3u];
            let _e487 = index;
            let _e488 = columns;
            y_1 = (i32(_e485) + ((_e487 / _e488) * 9i));
            let _e494 = unnamed.bakedLight[1i];
            let _e496 = at_2;
            let _e498 = spacing;
            probe = (_e494.xyz + (vec3<f32>(_e496) * _e498));
            let _e501 = probe;
            let _e502 = world;
            param_26 = (_e501 - _e502);
            let _e504 = (*n_3);
            param_27 = _e504;
            let _e505 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_26), (&param_27));
            let _e506 = (*n_3);
            facing = ((0.5f * dot(_e505, _e506)) + 0.5f);
            let _e510 = facing;
            let _e511 = facing;
            let _e514 = weight;
            weight = (_e514 * ((_e510 * _e511) + 0.05f));
            let _e516 = from_;
            let _e517 = probe;
            away_1 = (_e516 - _e517);
            let _e519 = away_1;
            range = length(_e519);
            let _e521 = x_1;
            let _e523 = y_1;
            let _e529 = away_1;
            param_28 = _e529;
            let _e530 = (*n_3);
            param_29 = _e530;
            let _e531 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_28), (&param_29));
            param_30 = _e531;
            let _e532 = octahedral_u0028_vf3_u003b((&param_30));
            tile = ((vec2<f32>(f32(_e521), f32((_e523 + 1i))) + vec2(1f)) + (_e532 * 6f));
            let _e537 = unnamed.bakedLight[0i];
            let _e539 = tile;
            let _e541 = textureDimensions(environmentMapTexture, 0i);
            let _e545 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e537.xy + _e539) / vec2<f32>(vec2<i32>(_e541))), 0f);
            moments = _e545.xy;
            let _e547 = range;
            let _e549 = moments[0u];
            if (_e547 > _e549) {
                let _e552 = moments[1u];
                let _e554 = moments[0u];
                let _e556 = moments[0u];
                variance = abs((_e552 - (_e554 * _e556)));
                let _e560 = range;
                let _e562 = moments[0u];
                past = (_e560 - _e562);
                let _e564 = variance;
                let _e565 = variance;
                let _e566 = past;
                let _e567 = past;
                seen = (_e564 / max((_e565 + (_e566 * _e567)), 0.00000001f));
                let _e572 = seen;
                let _e573 = seen;
                let _e575 = seen;
                let _e578 = weight;
                weight = (_e578 * max(((_e572 * _e573) * _e575), 0.0001f));
            }
            let _e580 = x_1;
            param_31 = (_e580 + 3i);
            let _e582 = y_1;
            param_32 = _e582;
            let _e583 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_31), (&param_32));
            if (_e583.x < 0.5f) {
                let _e586 = weight;
                weight = (_e586 * 0.001f);
            }
            let _e588 = weight;
            let _e589 = x_1;
            param_33 = _e589;
            let _e590 = y_1;
            param_34 = _e590;
            let _e591 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_33), (&param_34));
            let _e592 = across;
            let _e594 = x_1;
            param_35 = (_e594 + 1i);
            let _e596 = y_1;
            param_36 = _e596;
            let _e597 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_35), (&param_36));
            let _e598 = across;
            let _e600 = x_1;
            param_37 = (_e600 + 2i);
            let _e602 = y_1;
            param_38 = _e602;
            let _e603 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_37), (&param_38));
            let _e604 = across;
            let _e609 = light_3;
            light_3 = (_e609 + (max(vec3<f32>(dot(_e591, _e592), dot(_e597, _e598), dot(_e603, _e604)), vec3<f32>(0f, 0f, 0f)) * _e588));
            let _e611 = weight;
            let _e612 = total;
            total = (_e612 + _e611);
            continue;
        } else {
            break;
        }
        continuing {
            let _e614 = i_3;
            i_3 = (_e614 + 1i);
        }
    }
    let _e616 = light_3;
    let _e617 = total;
    let _e620 = (_e616 / vec3(max(_e617, 0.000000000001f)));
    let _e621 = inside_3;
    return vec4<f32>(_e620.x, _e620.y, _e620.z, _e621);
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
    let _e309 = unnamed.bakedLight[0i][2u];
    width = i32(_e309);
    let _e311 = chart;
    let _e312 = width;
    let _e323 = unnamed.bakedLight[2i][3u];
    let _e325 = chart;
    let _e326 = width;
    param_39 = (_e311 - (i32(floor((f32(_e311) / f32(_e312)))) * _e312));
    param_40 = (i32(_e323) + (_e325 / _e326));
    let _e329 = bakedTexel_u0028_i1_u003b_i1_u003b((&param_39), (&param_40));
    place = _e329;
    let _e332 = unnamed.bakedLight[0i];
    let _e334 = place;
    let _e339 = place;
    at_3 = (((_e332.xy + _e334.xy) + vec2(0.5f)) + (vec2<f32>(0f, 0f) * (_e339.zw - vec2(1f))));
    let _e345 = textureDimensions(environmentMapTexture, 0i);
    size_1 = vec2<f32>(vec2<i32>(_e345));
    let _e348 = at_3;
    let _e349 = size_1;
    let _e351 = textureSampleLevel(environmentMapTexture, environmentMapSampler, (_e348 / _e349), 0f);
    light_4 = _e351.xyz;
    let _e353 = at_3;
    let _e357 = unnamed.bakedLight[0i][3u];
    let _e360 = size_1;
    let _e362 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e353 + vec2<f32>(0f, _e357)) / _e360), 0f);
    from_1 = _e362.xyz;
    let _e364 = from_1;
    let _e365 = surfaceNormal;
    param_41 = _e365;
    let _e366 = (*n_4);
    param_42 = _e366;
    let _e367 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_41), (&param_42));
    flatLight = (1f + max(dot(_e364, _e367), 0f));
    let _e371 = light_4;
    let _e372 = from_1;
    let _e373 = (*n_4);
    let _e376 = flatLight;
    return (_e371 * clamp(((1f + dot(_e372, _e373)) / _e376), 0f, 2f));
}

fn bakedIrradiance_u0028_vf3_u003b_vf3_u003b(n_5: ptr<function, vec3<f32>>, v_2: ptr<function, vec3<f32>>) -> vec4<f32> {
    var local_9: vec4<f32>;
    var param_43: vec3<f32>;
    var param_44: vec3<f32>;
    var param_45: vec3<f32>;
    var phi_5090_: bool;

    phi_5090_ = NO_BAKED_LIGHT;
    if !(NO_BAKED_LIGHT) {
        let _e303 = unnamed.bakedLight[0i][2u];
        phi_5090_ = (_e303 < 0.5f);
    }
    let _e306 = phi_5090_;
    if _e306 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e309 = unnamed.skyLight[1i];
    let _e310 = _e309.xyz;
    if false {
        let _e315 = (*n_5);
        param_43 = _e315;
        let _e316 = lightmapLight_u0028_vf3_u003b((&param_43));
        local_9 = vec4<f32>(_e316.x, _e316.y, _e316.z, 1f);
    } else {
        let _e321 = (*n_5);
        param_44 = _e321;
        let _e322 = (*v_2);
        param_45 = _e322;
        let _e323 = probeLight_u0028_vf3_u003b_vf3_u003b((&param_44), (&param_45));
        local_9 = _e323;
    }
    let _e324 = local_9;
    return (vec4<f32>(_e310.x, _e310.y, _e310.z, 1f) * _e324);
}

fn screenOcclusion_u0028_() -> f32 {
    var phi_4579_: bool;

    phi_4579_ = NO_SCREEN_OCCLUSION;
    if !(NO_SCREEN_OCCLUSION) {
        let _e297 = unnamed.reflectionData[3i][0u];
        phi_4579_ = (_e297 < 0.5f);
    }
    let _e300 = phi_4579_;
    if _e300 {
        return 1f;
    }
    let _e301 = gl_FragCoord_1;
    let _e304 = textureLoad(ambientOcclusionTexture, vec2<i32>(_e301.xy), 0i);
    return _e304.x;
}

fn historyUV_u0028_vf3_u003b(ndc_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var uv_2: vec2<f32>;

    let _e295 = (*ndc_1);
    uv_2 = ((_e295.xy * 0.5f) + vec2(0.5f));
    let _e301 = uv_2[1u];
    uv_2[1u] = (1f - _e301);
    let _e304 = uv_2;
    return _e304;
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
    var early: f32;
    var local_10: f32;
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
    var phi_4135_: bool;
    var phi_4156_: bool;

    let _e352 = unnamed.reflectionData[0i];
    settings = _e352;
    let _e355 = unnamed.reflectionData[1i];
    history = _e355;
    phi_3953_ = NO_SCREEN_REFLECTIONS;
    if !(NO_SCREEN_REFLECTIONS) {
        let _e360 = unnamed.reflectionData[3i][1u];
        phi_3953_ = (_e360 < 0.5f);
    }
    let _e363 = phi_3953_;
    phi_3960_ = _e363;
    if !(_e363) {
        let _e366 = history[2u];
        phi_3960_ = (_e366 < 0.5f);
    }
    let _e369 = phi_3960_;
    phi_3968_ = _e369;
    if !(_e369) {
        let _e371 = (*roughness_2);
        let _e373 = history[0u];
        phi_3968_ = (_e371 >= _e373);
    }
    let _e376 = phi_3968_;
    phi_3975_ = _e376;
    if !(_e376) {
        let _e379 = settings[0u];
        phi_3975_ = (_e379 <= 0f);
    }
    let _e382 = phi_3975_;
    if _e382 {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e383 = (*v_3);
    let _e385 = (*n_6);
    r_1 = reflect(-(_e383), _e385);
    let _e388 = history[0u];
    let _e391 = history[0u];
    let _e392 = (*roughness_2);
    let _e395 = r_1;
    let _e396 = (*v_3);
    fade = ((1f - smoothstep((0.7f * _e388), _e391, _e392)) * (1f - smoothstep(0.55f, 0.9f, dot(_e395, _e396))));
    let _e401 = fade;
    if (_e401 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e404 = settings[1u];
    reach_1 = _e404;
    let _e406 = settings[3u];
    thickness = _e406;
    let _e408 = settings[2u];
    steps = i32(_e408);
    let _e411 = unnamed_1.camera;
    let _e413 = world;
    eyeDistance = distance(_e411.xyz, _e413);
    let _e415 = world;
    let _e416 = (*n_6);
    let _e417 = eyeDistance;
    start = (_e415 + (_e416 * max(0.01f, (0.002f * _e417))));
    let _e424 = unnamed.reflectionMatrices[0i];
    let _e425 = start;
    origin = (_e424 * vec4<f32>(_e425.x, _e425.y, _e425.z, 1f));
    let _e433 = unnamed.reflectionMatrices[0i];
    let _e434 = r_1;
    along = (_e433 * vec4<f32>(_e434.x, _e434.y, _e434.z, 0f));
    let _e441 = history[1u];
    if (_e441 < 0f) {
        local_10 = 0f;
    } else {
        let _e443 = gl_FragCoord_1;
        let _e446 = history[1u];
        local_10 = fract((52.982918f * fract(dot((_e443.xy + vec2((5.588238f * _e446))), vec2<f32>(0.06711056f, 0.00583715f)))));
    }
    let _e454 = local_10;
    early = _e454;
    last_1 = 0f;
    found = -1f;
    k = 1i;
    loop {
        let _e455 = k;
        if (_e455 <= 64i) {
            let _e457 = k;
            let _e458 = steps;
            if (_e457 > _e458) {
                break;
            }
            let _e460 = k;
            let _e462 = early;
            let _e464 = steps;
            f_1 = ((f32(_e460) - _e462) / f32(_e464));
            let _e467 = reach_1;
            let _e468 = f_1;
            let _e470 = f_1;
            t_1 = ((_e467 * _e468) * _e470);
            let _e472 = origin;
            let _e473 = along;
            let _e474 = t_1;
            clip = (_e472 + (_e473 * _e474));
            let _e478 = clip[3u];
            if (_e478 <= 0f) {
                break;
            }
            let _e480 = clip;
            let _e483 = clip[3u];
            ndc_2 = (_e480.xyz / vec3(_e483));
            let _e486 = ndc_2;
            let _e490 = any((abs(_e486.xy) > vec2<f32>(1f, 1f)));
            phi_4135_ = _e490;
            if !(_e490) {
                let _e493 = ndc_2[2u];
                phi_4135_ = (_e493 > 1f);
            }
            let _e496 = phi_4135_;
            if _e496 {
                break;
            }
            let _e497 = ndc_2;
            param_46 = _e497;
            let _e498 = historyUV_u0028_vf3_u003b((&param_46));
            let _e499 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e498, 0f);
            d_3 = _e499.x;
            let _e501 = d_3;
            let _e502 = (_e501 < 0.9999998f);
            phi_4156_ = _e502;
            if _e502 {
                let _e503 = d_3;
                let _e505 = ndc_2[2u];
                phi_4156_ = (_e503 < _e505);
            }
            let _e508 = phi_4156_;
            if _e508 {
                let _e511 = unnamed.reflectionMatrices[1i];
                let _e512 = ndc_2;
                let _e513 = _e512.xy;
                let _e514 = d_3;
                h_1 = (_e511 * vec4<f32>(_e513.x, _e513.y, _e514, 1f));
                let _e520 = unnamed_1.camera;
                let _e522 = start;
                let _e523 = r_1;
                let _e524 = t_1;
                let _e529 = unnamed_1.camera;
                let _e531 = h_1;
                let _e534 = h_1[3u];
                gap_1 = (distance(_e520.xyz, (_e522 + (_e523 * _e524))) - distance(_e529.xyz, (_e531.xyz / vec3(_e534))));
                let _e539 = gap_1;
                let _e540 = thickness;
                let _e541 = t_1;
                let _e542 = last_1;
                if (_e539 < (_e540 + (_e541 - _e542))) {
                    let _e546 = t_1;
                    found = _e546;
                    break;
                }
            }
            let _e547 = t_1;
            last_1 = _e547;
            continue;
        } else {
            break;
        }
        continuing {
            let _e548 = k;
            k = (_e548 + 1i);
        }
    }
    let _e550 = found;
    if (_e550 < 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e552 = last_1;
    lo_2 = _e552;
    let _e553 = found;
    hi_2 = _e553;
    k_1 = 0i;
    loop {
        let _e554 = k_1;
        if (_e554 < 6i) {
            let _e556 = lo_2;
            let _e557 = hi_2;
            mid = (0.5f * (_e556 + _e557));
            let _e560 = origin;
            let _e561 = along;
            let _e562 = mid;
            clip_1 = (_e560 + (_e561 * _e562));
            let _e565 = clip_1;
            let _e568 = clip_1[3u];
            ndc_3 = (_e565.xyz / vec3(_e568));
            let _e571 = ndc_3;
            param_47 = _e571;
            let _e572 = historyUV_u0028_vf3_u003b((&param_47));
            let _e573 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e572, 0f);
            d_4 = _e573.x;
            let _e575 = d_4;
            let _e577 = ndc_3[2u];
            if (_e575 < _e577) {
                let _e579 = mid;
                hi_2 = _e579;
            } else {
                let _e580 = mid;
                lo_2 = _e580;
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e581 = k_1;
            k_1 = (_e581 + 1i);
        }
    }
    let _e583 = origin;
    let _e584 = along;
    let _e585 = hi_2;
    clip_2 = (_e583 + (_e584 * _e585));
    let _e588 = clip_2;
    let _e591 = clip_2[3u];
    ndc_4 = (_e588.xyz / vec3(_e591));
    let _e594 = ndc_4;
    param_48 = _e594;
    let _e595 = historyUV_u0028_vf3_u003b((&param_48));
    uv_3 = _e595;
    let _e596 = uv_3;
    let _e597 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e596, 0f);
    d_5 = _e597.x;
    let _e599 = d_5;
    if (_e599 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e603 = unnamed.reflectionMatrices[1i];
    let _e604 = ndc_4;
    let _e605 = _e604.xy;
    let _e606 = d_5;
    h_2 = (_e603 * vec4<f32>(_e605.x, _e605.y, _e606, 1f));
    let _e611 = h_2;
    let _e614 = h_2[3u];
    hit_1 = (_e611.xyz / vec3(_e614));
    let _e619 = unnamed.reflectionMatrices[2i];
    let _e620 = hit_1;
    before = (_e619 * vec4<f32>(_e620.x, _e620.y, _e620.z, 1f));
    let _e627 = before[3u];
    if (_e627 <= 0f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e629 = before;
    let _e632 = before[3u];
    previous = (_e629.xyz / vec3(_e632));
    let _e635 = previous;
    if any((abs(_e635.xy) > vec2<f32>(1f, 1f))) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e640 = previous;
    param_49 = _e640;
    let _e641 = historyUV_u0028_vf3_u003b((&param_49));
    back = _e641;
    let _e642 = back;
    let _e643 = textureSampleLevel(previousDepthTexture, previousDepthSampler, _e642, 0f);
    pd = _e643.x;
    let _e645 = pd;
    if (_e645 >= 0.9999998f) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e649 = unnamed.reflectionMatrices[3i];
    let _e650 = previous;
    let _e651 = _e650.xy;
    let _e652 = pd;
    ph = (_e649 * vec4<f32>(_e651.x, _e651.y, _e652, 1f));
    let _e657 = thickness;
    let _e660 = unnamed_1.camera;
    let _e662 = hit_1;
    tolerance = max((0.5f * _e657), (0.02f * distance(_e660.xyz, _e662)));
    let _e666 = ph;
    let _e669 = ph[3u];
    let _e672 = hit_1;
    let _e674 = tolerance;
    if (distance((_e666.xyz / vec3(_e669)), _e672) > _e674) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e676 = textureDimensions(reflectionHistoryTexture, 0i);
    size_2 = vec2<f32>(vec2<i32>(_e676));
    let _e679 = size_2;
    limit = (vec2(1f) - (vec2(0.5f) / _e679));
    let _e684 = back;
    let _e685 = size_2;
    let _e688 = limit;
    let _e690 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp(_e684, (vec2(0.5f) / _e685), _e688), 0f);
    c_5 = _e690.xyz;
    let _e692 = (*roughness_2);
    let _e693 = (*roughness_2);
    let _e695 = hi_2;
    let _e698 = unnamed_1.camera;
    let _e700 = hit_1;
    spread = min((((_e692 * _e693) * _e695) / max(distance(_e698.xyz, _e700), 0.1f)), 0.05f);
    let _e705 = spread;
    let _e707 = size_2[1u];
    if ((_e705 * _e707) >= 1f) {
        let _e710 = spread;
        let _e712 = size_2[1u];
        let _e715 = size_2[0u];
        let _e717 = spread;
        o = vec2<f32>(((_e710 * _e712) / _e715), _e717);
        let _e719 = back;
        let _e720 = o;
        let _e722 = size_2;
        let _e725 = limit;
        let _e727 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e719 + _e720), (vec2(0.5f) / _e722), _e725), 0f);
        let _e729 = c_5;
        c_5 = (_e729 + _e727.xyz);
        let _e731 = back;
        let _e732 = o;
        let _e734 = size_2;
        let _e737 = limit;
        let _e739 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e731 - _e732), (vec2(0.5f) / _e734), _e737), 0f);
        let _e741 = c_5;
        c_5 = (_e741 + _e739.xyz);
        let _e743 = back;
        let _e745 = o[0u];
        let _e747 = o[1u];
        let _e751 = size_2;
        let _e754 = limit;
        let _e756 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e743 + vec2<f32>(_e745, -(_e747))), (vec2(0.5f) / _e751), _e754), 0f);
        let _e758 = c_5;
        c_5 = (_e758 + _e756.xyz);
        let _e760 = back;
        let _e762 = o[0u];
        let _e765 = o[1u];
        let _e768 = size_2;
        let _e771 = limit;
        let _e773 = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, clamp((_e760 + vec2<f32>(-(_e762), _e765)), (vec2(0.5f) / _e768), _e771), 0f);
        let _e775 = c_5;
        c_5 = (_e775 + _e773.xyz);
        let _e777 = c_5;
        c_5 = (_e777 * 0.2f);
    }
    let _e780 = surfaceMode[1u];
    if (_e780 < 0.5f) {
        let _e782 = c_5;
        param_50 = _e782;
        let _e783 = srgbToLinear_u0028_vf3_u003b((&param_50));
        c_5 = _e783;
    }
    let _e786 = unnamed_1.sun[3u];
    let _e788 = c_5;
    c_5 = (_e788 / vec3(max(_e786, 0.000001f)));
    let _e791 = uv_3;
    let _e792 = uv_3;
    let _e796 = back;
    let _e797 = back;
    edge_1 = min(min(_e791, (vec2(1f) - _e792)), min(_e796, (vec2(1f) - _e797)));
    let _e802 = fade;
    let _e804 = edge_1[0u];
    let _e806 = edge_1[1u];
    confidence = (_e802 * smoothstep(0f, 0.06f, min(_e804, _e806)));
    let _e810 = hi_2;
    let _e811 = reach_1;
    let _e815 = confidence;
    confidence = (_e815 * (1f - smoothstep(0.75f, 1f, (_e810 / _e811))));
    let _e817 = c_5;
    let _e818 = max(_e817, vec3<f32>(0f, 0f, 0f));
    let _e819 = confidence;
    let _e821 = settings[0u];
    return vec4<f32>(_e818.x, _e818.y, _e818.z, (_e819 * _e821));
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

    let _e363 = unnamed.localLights[0i][1u];
    intensity = _e363;
    (*reflection_1) = vec3<f32>(0f, 0f, 0f);
    let _e364 = (*n_7);
    param_51 = _e364;
    let _e365 = (*v_4);
    param_52 = _e365;
    let _e366 = (*roughness_3);
    param_53 = _e366;
    let _e367 = screenReflection_u0028_vf3_u003b_vf3_u003b_f1_u003b((&param_51), (&param_52), (&param_53));
    traced = _e367;
    let _e368 = screenOcclusion_u0028_();
    let _e369 = (*ao_1);
    (*ao_1) = (_e369 * _e368);
    let _e371 = (*n_7);
    param_54 = _e371;
    let _e372 = (*v_4);
    param_55 = _e372;
    let _e373 = bakedIrradiance_u0028_vf3_u003b_vf3_u003b((&param_54), (&param_55));
    baked = _e373;
    let _e374 = intensity;
    if (_e374 < 0f) {
        let _e376 = baked;
        let _e379 = baked[3u];
        let _e382 = (*base_2);
        let _e384 = (*metallic_1);
        ambient = ((mix(vec3<f32>(0.12f, 0.12f, 0.12f), _e376.xyz, vec3(_e379)) * _e382) * (1f - _e384));
        let _e388 = traced[3u];
        if (_e388 > 0f) {
            let _e390 = (*n_7);
            let _e391 = (*v_4);
            nv = clamp(dot(_e390, _e391), 0f, 1f);
            c0_ = vec4<f32>(-1f, -0.0275f, -0.572f, 0.022f);
            c1_ = vec4<f32>(1f, 0.0425f, 1.04f, -0.04f);
            let _e394 = (*roughness_3);
            let _e395 = c0_;
            let _e397 = c1_;
            q_1 = ((_e395 * _e394) + _e397);
            let _e400 = q_1[0u];
            let _e402 = q_1[0u];
            let _e404 = nv;
            let _e409 = q_1[0u];
            let _e412 = q_1[1u];
            a004_ = ((min((_e400 * _e402), exp2((-9.28f * _e404))) * _e409) + _e412);
            let _e414 = a004_;
            let _e416 = q_1;
            ab = ((vec2<f32>(-1.04f, 1.04f) * _e414) + _e416.zw);
            let _e419 = traced;
            let _e422 = traced[3u];
            let _e424 = (*base_2);
            let _e425 = (*metallic_1);
            let _e429 = ab[0u];
            let _e432 = ab[1u];
            let _e436 = (*ao_1);
            (*reflection_1) = (((_e419.xyz * _e422) * ((mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e424, vec3(_e425)) * _e429) + vec3(_e432))) * _e436);
        }
        let _e438 = ambient;
        let _e439 = (*ao_1);
        let _e441 = (*reflection_1);
        return ((_e438 * _e439) + _e441);
    }
    let _e446 = unnamed.reflectionData[2i][1u];
    layers = max(_e446, 1f);
    let _e448 = layers;
    grid_2 = vec2<f32>(6f, (8f * _e448));
    let _e451 = textureDimensions(environmentMapTexture, 0i);
    pitch_3 = (f32(vec2<i32>(_e451).x) / 6f);
    let _e459 = unnamed.bakedLight[3i][3u];
    if (_e459 > 0f) {
        let _e464 = unnamed.bakedLight[3i][3u];
        pitch_3 = _e464;
        let _e465 = textureDimensions(environmentMapTexture, 0i);
        let _e468 = pitch_3;
        grid_2 = (vec2<f32>(vec2<i32>(_e465)) / vec2(_e468));
    }
    let _e471 = (*v_4);
    let _e473 = (*n_7);
    r_2 = reflect(-(_e471), _e473);
    prefiltered = vec3<f32>(0f, 0f, 0f);
    irradianceOverPi = vec3<f32>(0f, 0f, 0f);
    rest = 1f;
    let _e478 = unnamed.reflectionData[2i][0u];
    probes = i32(_e478);
    if NO_PROBES {
        probes = 0i;
    }
    i_4 = 0i;
    loop {
        let _e480 = i_4;
        if (_e480 < 4i) {
            let _e482 = i_4;
            let _e483 = probes;
            let _e485 = rest;
            if ((_e482 >= _e483) || (_e485 <= 0f)) {
                break;
            }
            let _e488 = i_4;
            param_56 = _e488;
            let _e489 = world;
            param_57 = _e489;
            let _e490 = probeWeight_u0028_i1_u003b_vf3_u003b((&param_56), (&param_57));
            let _e491 = rest;
            w = min(_e490, _e491);
            let _e493 = w;
            if (_e493 <= 0f) {
                continue;
            }
            let _e495 = w;
            let _e496 = i_4;
            let _e502 = unnamed.reflectionData[(5i + (2i * _e496))][3u];
            scale = (_e495 * _e502);
            let _e504 = scale;
            let _e505 = i_4;
            param_58 = _e505;
            let _e506 = world;
            param_59 = _e506;
            let _e507 = r_2;
            param_60 = _e507;
            let _e508 = probeDirection_u0028_i1_u003b_vf3_u003b_vf3_u003b((&param_58), (&param_59), (&param_60));
            param_61 = _e508;
            let _e509 = pitch_3;
            param_62 = _e509;
            let _e510 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_61), (&param_62));
            let _e511 = i_4;
            param_63 = _e510;
            param_64 = f32((_e511 + 1i));
            let _e514 = (*roughness_3);
            param_65 = _e514;
            let _e515 = grid_2;
            param_66 = _e515;
            let _e516 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_63), (&param_64), (&param_65), (&param_66));
            let _e518 = prefiltered;
            prefiltered = (_e518 + (_e516 * _e504));
            let _e520 = scale;
            let _e521 = (*n_7);
            param_67 = _e521;
            let _e522 = pitch_3;
            param_68 = _e522;
            let _e523 = cubeFace_u0028_vf3_u003b_f1_u003b((&param_67), (&param_68));
            let _e524 = i_4;
            param_69 = _e523;
            param_70 = f32((_e524 + 1i));
            let _e527 = grid_2;
            param_71 = _e527;
            let _e528 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_69), (&param_70), (&param_71));
            let _e530 = irradianceOverPi;
            irradianceOverPi = (_e530 + (_e528 * _e520));
            let _e532 = w;
            let _e533 = rest;
            rest = (_e533 - _e532);
            continue;
        } else {
            break;
        }
        continuing {
            let _e535 = i_4;
            i_4 = (_e535 + 1i);
        }
    }
    let _e537 = rest;
    if (_e537 > 0f) {
        let _e539 = rest;
        let _e540 = intensity;
        let _e542 = r_2;
        param_72 = _e542;
        let _e543 = pitch_3;
        param_73 = _e543;
        let _e544 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_72), (&param_73));
        param_74 = _e544;
        param_75 = 0f;
        let _e545 = (*roughness_3);
        param_76 = _e545;
        let _e546 = grid_2;
        param_77 = _e546;
        let _e547 = layerSpecular_u0028_vf2_u003b_f1_u003b_f1_u003b_vf2_u003b((&param_74), (&param_75), (&param_76), (&param_77));
        let _e549 = prefiltered;
        prefiltered = (_e549 + (_e547 * (_e539 * _e540)));
        let _e551 = rest;
        let _e552 = intensity;
        let _e554 = (*n_7);
        param_78 = _e554;
        let _e555 = pitch_3;
        param_79 = _e555;
        let _e556 = environmentFace_u0028_vf3_u003b_f1_u003b((&param_78), (&param_79));
        param_80 = _e556;
        param_81 = 0f;
        let _e557 = grid_2;
        param_82 = _e557;
        let _e558 = layerDiffuse_u0028_vf2_u003b_f1_u003b_vf2_u003b((&param_80), (&param_81), (&param_82));
        let _e560 = irradianceOverPi;
        irradianceOverPi = (_e560 + (_e558 * (_e551 * _e552)));
    }
    let _e563 = baked[3u];
    if (_e563 > 0f) {
        let _e565 = baked;
        let _e568 = irradianceOverPi;
        dark = min(1f, (dot(_e565.xyz, vec3<f32>(0.2126f, 0.7152f, 0.0722f)) / max(dot(_e568, vec3<f32>(0.2126f, 0.7152f, 0.0722f)), 0.0001f)));
        let _e573 = dark;
        let _e575 = baked[3u];
        let _e577 = prefiltered;
        prefiltered = (_e577 * mix(1f, _e573, _e575));
        let _e579 = irradianceOverPi;
        let _e580 = baked;
        let _e583 = baked[3u];
        irradianceOverPi = mix(_e579, _e580.xyz, vec3(_e583));
    }
    let _e586 = prefiltered;
    let _e587 = traced;
    let _e590 = traced[3u];
    prefiltered = mix(_e586, _e587.xyz, vec3(_e590));
    let _e593 = (*n_7);
    let _e594 = (*v_4);
    let _e597 = (*roughness_3);
    param_83 = vec2<f32>(clamp(dot(_e593, _e594), 0f, 1f), _e597);
    let _e599 = pitch_3;
    param_84 = _e599;
    let _e600 = innerTile_u0028_vf2_u003b_f1_u003b((&param_83), (&param_84));
    lut = _e600;
    let _e601 = lut;
    let _e603 = grid_2;
    let _e605 = textureSampleLevel(environmentMapTexture, environmentMapSampler, ((_e601 + vec2<f32>(0f, 7f)) / _e603), 0f);
    ab_1 = _e605.xy;
    let _e607 = (*base_2);
    let _e608 = (*metallic_1);
    f0_ = mix(vec3<f32>(0.04f, 0.04f, 0.04f), _e607, vec3(_e608));
    let _e611 = f0_;
    let _e613 = ab_1[0u];
    let _e616 = ab_1[1u];
    f_2 = ((_e611 * _e613) + vec3(_e616));
    let _e619 = (*ao_1);
    let _e620 = prefiltered;
    let _e622 = f_2;
    (*reflection_1) = ((_e620 * _e619) * _e622);
    let _e624 = (*reflection_1);
    let _e625 = (*ao_1);
    let _e626 = irradianceOverPi;
    let _e628 = (*base_2);
    let _e630 = (*metallic_1);
    let _e633 = f_2;
    return (_e624 + ((((_e626 * _e625) * _e628) * (1f - _e630)) * (vec3(1f) - _e633)));
}

fn lightTexel_u0028_i1_u003b(index_1: ptr<function, i32>) -> vec4<f32> {
    let _e294 = (*index_1);
    let _e296 = (*index_1);
    let _e300 = textureLoad(localLightDataTexture, vec2<i32>((_e294 & 255i), (_e296 >> u32(8i))), 0i);
    return _e300;
}

fn localShadowMatrix_u0028_i1_u003b(tile_1: ptr<function, i32>) -> mat4x4<f32> {
    var at_4: i32;
    var param_85: i32;
    var param_86: i32;
    var param_87: i32;
    var param_88: i32;

    let _e302 = unnamed.localLights[0i][0u];
    let _e305 = (*tile_1);
    at_4 = ((4i * i32(_e302)) + (4i * _e305));
    let _e308 = at_4;
    param_85 = _e308;
    let _e309 = lightTexel_u0028_i1_u003b((&param_85));
    let _e310 = at_4;
    param_86 = (_e310 + 1i);
    let _e312 = lightTexel_u0028_i1_u003b((&param_86));
    let _e313 = at_4;
    param_87 = (_e313 + 2i);
    let _e315 = lightTexel_u0028_i1_u003b((&param_87));
    let _e316 = at_4;
    param_88 = (_e316 + 3i);
    let _e318 = lightTexel_u0028_i1_u003b((&param_88));
    return mat4x4<f32>(vec4<f32>(_e309.x, _e309.y, _e309.z, _e309.w), vec4<f32>(_e312.x, _e312.y, _e312.z, _e312.w), vec4<f32>(_e315.x, _e315.y, _e315.z, _e315.w), vec4<f32>(_e318.x, _e318.y, _e318.z, _e318.w));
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
    var local_11: i32;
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

    let _e328 = textureDimensions(localShadowMapTexture, 0i);
    size_3 = vec2<f32>(vec2<i32>(_e328));
    let _e332 = size_3[0u];
    tile_2 = vec2((_e332 / 6f));
    let _e335 = (*setting);
    slot = (i32(_e335) - 1i);
    let _e339 = size_3[1u];
    let _e341 = tile_2[1u];
    rows = i32(((_e339 / _e341) + 0.5f));
    let _e345 = (*distanceToLight);
    let _e348 = tile_2[0u];
    footprint = ((2f * _e345) / _e348);
    let _e350 = (*spot);
    if _e350 {
        let _e351 = (*outerCos);
        let _e352 = (*outerCos);
        let _e357 = (*outerCos);
        let _e361 = footprint;
        footprint = (_e361 * min(1f, (sqrt(max(0f, (1f - (_e351 * _e352)))) / max(0.001f, _e357))));
    }
    let _e363 = surfaceNormal;
    param_89 = _e363;
    param_90 = vec3<f32>(0f, 1f, 0f);
    let _e364 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_89), (&param_90));
    normal = _e364;
    let _e365 = normal;
    let _e366 = (*l);
    nl = dot(_e365, _e366);
    let _e368 = nl;
    if (_e368 < 0f) {
        let _e370 = normal;
        normal = -(_e370);
    }
    let _e372 = world;
    let _e373 = footprint;
    let _e374 = normal;
    let _e375 = nl;
    let _e376 = nl;
    let _e382 = (*l);
    receiver = (_e372 + (((_e374 * sqrt(max(0f, (1f - (_e375 * _e376))))) + (_e382 * 0.125f)) * _e373));
    let _e387 = (*spot);
    if _e387 {
        local_11 = 0i;
    } else {
        let _e388 = receiver;
        let _e389 = (*position);
        param_91 = (_e388 - _e389);
        let _e391 = pointFace_u0028_vf3_u003b((&param_91));
        local_11 = _e391;
    }
    let _e392 = local_11;
    face_3 = _e392;
    let _e393 = slot;
    let _e394 = rows;
    let _e396 = face_3;
    let _e398 = slot;
    let _e399 = rows;
    cell_1 = vec2<i32>(((_e393 / _e394) + _e396), (_e398 - (i32(floor((f32(_e398) / f32(_e399)))) * _e399)));
    let _e409 = cell_1[1u];
    let _e412 = cell_1[0u];
    param_92 = ((6i * _e409) + _e412);
    let _e414 = localShadowMatrix_u0028_i1_u003b((&param_92));
    let _e415 = receiver;
    clip_3 = (_e414 * vec4<f32>(_e415.x, _e415.y, _e415.z, 1f));
    let _e422 = clip_3[3u];
    if (_e422 <= 0f) {
        return 1f;
    }
    let _e424 = clip_3;
    let _e427 = clip_3[3u];
    p_5 = (_e424.xyz / vec3(_e427));
    let _e431 = p_5[2u];
    let _e432 = (_e431 < 0f);
    phi_3058_ = _e432;
    if !(_e432) {
        let _e435 = p_5[2u];
        phi_3058_ = (_e435 > 1f);
    }
    let _e438 = phi_3058_;
    phi_3069_ = _e438;
    if !(_e438) {
        let _e440 = p_5;
        phi_3069_ = any((abs(_e440.xy) > vec2<f32>(1.00001f, 1.00001f)));
    }
    let _e446 = phi_3069_;
    if _e446 {
        return 1f;
    }
    let _e447 = p_5;
    uv_4 = ((_e447.xy * 0.5f) + vec2(0.5f));
    let _e453 = uv_4[1u];
    uv_4[1u] = (1f - _e453);
    let _e456 = uv_4;
    let _e457 = tile_2;
    texel_1 = ((_e456 * _e457) - vec2(0.5f));
    let _e461 = texel_1;
    first_1 = (floor(_e461) + vec2(0.5f));
    let _e465 = tile_2;
    let _e466 = cell_1;
    origin_1 = (_e465 * vec2<f32>(_e466));
    let _e469 = origin_1;
    let _e470 = first_1;
    let _e471 = tile_2;
    let _e476 = size_3;
    lo_3 = ((_e469 + clamp(_e470, vec2<f32>(0.5f, 0.5f), (_e471 - vec2(0.5f)))) / _e476);
    let _e478 = origin_1;
    let _e479 = first_1;
    let _e482 = tile_2;
    let _e487 = size_3;
    hi_3 = ((_e478 + clamp((_e479 + vec2(1f)), vec2<f32>(0.5f, 0.5f), (_e482 - vec2(0.5f)))) / _e487);
    let _e489 = texel_1;
    f_3 = fract(_e489);
    let _e492 = p_5[2u];
    z = (_e492 - 0.0000005f);
    let _e494 = z;
    let _e495 = lo_3;
    let _e496 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e495, 0f);
    a_2 = step(_e494, _e496.x);
    let _e499 = z;
    let _e501 = hi_3[0u];
    let _e503 = lo_3[1u];
    let _e505 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e501, _e503), 0f);
    b = step(_e499, _e505.x);
    let _e508 = z;
    let _e510 = lo_3[0u];
    let _e512 = hi_3[1u];
    let _e514 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, vec2<f32>(_e510, _e512), 0f);
    c_6 = step(_e508, _e514.x);
    let _e517 = z;
    let _e518 = hi_3;
    let _e519 = textureSampleLevel(localShadowMapTexture, localShadowMapSampler, _e518, 0f);
    d_6 = step(_e517, _e519.x);
    let _e522 = a_2;
    let _e523 = b;
    let _e525 = f_3[0u];
    let _e527 = c_6;
    let _e528 = d_6;
    let _e530 = f_3[0u];
    let _e533 = f_3[1u];
    let _e535 = (*setting);
    return mix(mix(mix(_e522, _e523, _e525), mix(_e527, _e528, _e530), _e533), 1f, fract(_e535));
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
    var local_12: f32;
    var schlick: f32;
    var dielectric: vec3<f32>;
    var metal: vec3<f32>;

    let _e317 = (*v_5);
    let _e318 = (*l_1);
    param_93 = (_e317 + _e318);
    let _e320 = (*n_8);
    param_94 = _e320;
    let _e321 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_93), (&param_94));
    h_3 = _e321;
    let _e322 = (*n_8);
    let _e323 = (*l_1);
    nl_1 = clamp(dot(_e322, _e323), 0f, 1f);
    let _e326 = (*n_8);
    let _e327 = (*v_5);
    nv_1 = clamp(dot(_e326, _e327), 0f, 1f);
    let _e330 = (*n_8);
    let _e331 = h_3;
    nh = clamp(dot(_e330, _e331), 0f, 1f);
    let _e334 = (*v_5);
    let _e335 = h_3;
    vh = clamp(dot(_e334, _e335), 0f, 1f);
    let _e338 = (*roughness_4);
    let _e339 = (*roughness_4);
    alpha = (_e338 * _e339);
    let _e341 = alpha;
    let _e342 = alpha;
    a2_ = (_e341 * _e342);
    let _e344 = nh;
    let _e345 = nh;
    let _e348 = a2_;
    let _e349 = nh;
    let _e351 = nh;
    f_4 = ((1f - (_e344 * _e345)) + ((_e348 * _e349) * _e351));
    let _e354 = a2_;
    let _e355 = f_4;
    let _e357 = f_4;
    distribution = (_e354 / ((3.1415927f * _e355) * _e357));
    let _e360 = nl_1;
    let _e361 = nv_1;
    let _e362 = nv_1;
    let _e364 = a2_;
    let _e367 = a2_;
    let _e371 = nv_1;
    let _e372 = nl_1;
    let _e373 = nl_1;
    let _e375 = a2_;
    let _e378 = a2_;
    smith = ((_e360 * sqrt((((_e361 * _e362) * (1f - _e364)) + _e367))) + (_e371 * sqrt((((_e372 * _e373) * (1f - _e375)) + _e378))));
    let _e383 = smith;
    if (_e383 > 0f) {
        let _e385 = (*highlight);
        let _e386 = distribution;
        let _e388 = smith;
        local_12 = ((_e385 * _e386) * (0.5f / _e388));
    } else {
        local_12 = 0f;
    }
    let _e391 = local_12;
    specular = _e391;
    let _e392 = vh;
    schlick = pow((1f - _e392), 5f);
    let _e395 = (*base_3);
    let _e398 = specular;
    let _e400 = schlick;
    dielectric = mix((_e395 / vec3(3.1415927f)), vec3(_e398), vec3((0.04f + (0.96f * _e400))));
    let _e405 = (*base_3);
    let _e406 = schlick;
    let _e409 = specular;
    metal = (mix(_e405, vec3<f32>(1f, 1f, 1f), vec3(_e406)) * _e409);
    let _e411 = nl_1;
    let _e413 = dielectric;
    let _e414 = metal;
    let _e415 = (*metallic_2);
    return (mix(_e413, _e414, vec3(_e415)) * (3.1415927f * _e411));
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
    var local_13: vec2<f32>;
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

    let _e353 = (*i_5);
    let _e356 = unnamed.cascadeTexels[_e353];
    texel_2 = _e356;
    let _e359 = unnamed.cascadeView[3u];
    count_2 = _e359;
    let _e360 = textureDimensions(shadowMapTexture, 0i);
    size_4 = f32(vec2<i32>(_e360).y);
    let _e366 = unnamed.cascadeSettings[1u];
    let _e367 = texel_2;
    let _e368 = size_4;
    let _e371 = size_4;
    radius = max((_e366 / (_e367 * _e368)), (1.5f / _e371));
    let _e374 = (*i_5);
    let _e377 = unnamed.cascadeMatrices[_e374];
    m = _e377;
    let _e378 = m;
    let _e379 = (*p_6);
    let _e380 = (*n_9);
    let _e381 = texel_2;
    let _e384 = (_e379 + (_e380 * (1.4f * _e381)));
    c_7 = (_e378 * vec4<f32>(_e384.x, _e384.y, _e384.z, 1f));
    let _e390 = m;
    let _e391 = (*dpdx_);
    ex = (_e390 * vec4<f32>(_e391.x, _e391.y, _e391.z, 0f)).xyz;
    let _e398 = m;
    let _e399 = (*dpdy_);
    ey = (_e398 * vec4<f32>(_e399.x, _e399.y, _e399.z, 0f)).xyz;
    let _e406 = ex;
    ux = (_e406.xy * 0.5f);
    let _e409 = ey;
    uy = (_e409.xy * 0.5f);
    let _e412 = c_7;
    uv_5 = ((_e412.xy * 0.5f) + vec2(0.5f));
    let _e418 = uv_5[1u];
    uv_5[1u] = (1f - _e418);
    let _e422 = ux[1u];
    ux[1u] = -(_e422);
    let _e426 = uy[1u];
    uy[1u] = -(_e426);
    let _e430 = ux[0u];
    let _e432 = uy[1u];
    let _e435 = ux[1u];
    let _e437 = uy[0u];
    det = ((_e430 * _e432) - (_e435 * _e437));
    let _e440 = det;
    if (abs(_e440) > 0.00000000000001f) {
        let _e444 = ex[2u];
        let _e446 = uy[1u];
        let _e449 = ey[2u];
        let _e451 = ux[1u];
        let _e455 = ey[2u];
        let _e457 = ux[0u];
        let _e460 = ex[2u];
        let _e462 = uy[0u];
        let _e466 = det;
        local_13 = (vec2<f32>(((_e444 * _e446) - (_e449 * _e451)), ((_e455 * _e457) - (_e460 * _e462))) / vec2(_e466));
    } else {
        local_13 = vec2<f32>(0f, 0f);
    }
    let _e469 = local_13;
    slope = _e469;
    let _e470 = radius;
    let _e472 = texel_2;
    let _e474 = size_4;
    let _e476 = (*i_5);
    let _e479 = unnamed.cascadeDepths[_e476];
    limit_1 = ((((4f * _e470) * _e472) * _e474) / _e479);
    let _e482 = c_7[2u];
    let _e483 = texel_2;
    let _e485 = (*i_5);
    let _e488 = unnamed.cascadeDepths[_e485];
    let _e491 = slope;
    let _e493 = size_4;
    let _e495 = limit_1;
    z_1 = ((_e482 - ((0.6f * _e483) / _e488)) - min((length(_e491) / _e493), _e495));
    let _e498 = size_4;
    lo_4 = vec2((0.5f / _e498));
    let _e501 = lo_4;
    hi_4 = (vec2<f32>(1f, 1f) - _e501);
    v_6 = 0f;
    let _e503 = radius;
    offset = (vec2<f32>(-0.326f, -0.406f) * _e503);
    let _e505 = uv_5;
    let _e506 = offset;
    let _e508 = lo_4;
    let _e509 = hi_4;
    q_2 = clamp((_e505 + _e506), _e508, _e509);
    let _e511 = z_1;
    let _e512 = slope;
    let _e513 = offset;
    let _e515 = limit_1;
    let _e517 = limit_1;
    plane = (_e511 + clamp(dot(_e512, _e513), -(_e515), _e517));
    let _e520 = plane;
    let _e521 = (*i_5);
    let _e524 = q_2[0u];
    let _e526 = count_2;
    let _e529 = q_2[1u];
    let _e531 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e521) + _e524) / _e526), _e529), 0f);
    let _e534 = v_6;
    v_6 = (_e534 + step(_e520, _e531.x));
    let _e536 = radius;
    offset_1 = (vec2<f32>(-0.84f, -0.074f) * _e536);
    let _e538 = uv_5;
    let _e539 = offset_1;
    let _e541 = lo_4;
    let _e542 = hi_4;
    q_3 = clamp((_e538 + _e539), _e541, _e542);
    let _e544 = z_1;
    let _e545 = slope;
    let _e546 = offset_1;
    let _e548 = limit_1;
    let _e550 = limit_1;
    plane_1 = (_e544 + clamp(dot(_e545, _e546), -(_e548), _e550));
    let _e553 = plane_1;
    let _e554 = (*i_5);
    let _e557 = q_3[0u];
    let _e559 = count_2;
    let _e562 = q_3[1u];
    let _e564 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e554) + _e557) / _e559), _e562), 0f);
    let _e567 = v_6;
    v_6 = (_e567 + step(_e553, _e564.x));
    let _e569 = radius;
    offset_2 = (vec2<f32>(-0.696f, 0.457f) * _e569);
    let _e571 = uv_5;
    let _e572 = offset_2;
    let _e574 = lo_4;
    let _e575 = hi_4;
    q_4 = clamp((_e571 + _e572), _e574, _e575);
    let _e577 = z_1;
    let _e578 = slope;
    let _e579 = offset_2;
    let _e581 = limit_1;
    let _e583 = limit_1;
    plane_2 = (_e577 + clamp(dot(_e578, _e579), -(_e581), _e583));
    let _e586 = plane_2;
    let _e587 = (*i_5);
    let _e590 = q_4[0u];
    let _e592 = count_2;
    let _e595 = q_4[1u];
    let _e597 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e587) + _e590) / _e592), _e595), 0f);
    let _e600 = v_6;
    v_6 = (_e600 + step(_e586, _e597.x));
    let _e602 = radius;
    offset_3 = (vec2<f32>(-0.203f, 0.621f) * _e602);
    let _e604 = uv_5;
    let _e605 = offset_3;
    let _e607 = lo_4;
    let _e608 = hi_4;
    q_5 = clamp((_e604 + _e605), _e607, _e608);
    let _e610 = z_1;
    let _e611 = slope;
    let _e612 = offset_3;
    let _e614 = limit_1;
    let _e616 = limit_1;
    plane_3 = (_e610 + clamp(dot(_e611, _e612), -(_e614), _e616));
    let _e619 = plane_3;
    let _e620 = (*i_5);
    let _e623 = q_5[0u];
    let _e625 = count_2;
    let _e628 = q_5[1u];
    let _e630 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e620) + _e623) / _e625), _e628), 0f);
    let _e633 = v_6;
    v_6 = (_e633 + step(_e619, _e630.x));
    let _e635 = radius;
    offset_4 = (vec2<f32>(0.962f, -0.195f) * _e635);
    let _e637 = uv_5;
    let _e638 = offset_4;
    let _e640 = lo_4;
    let _e641 = hi_4;
    q_6 = clamp((_e637 + _e638), _e640, _e641);
    let _e643 = z_1;
    let _e644 = slope;
    let _e645 = offset_4;
    let _e647 = limit_1;
    let _e649 = limit_1;
    plane_4 = (_e643 + clamp(dot(_e644, _e645), -(_e647), _e649));
    let _e652 = plane_4;
    let _e653 = (*i_5);
    let _e656 = q_6[0u];
    let _e658 = count_2;
    let _e661 = q_6[1u];
    let _e663 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e653) + _e656) / _e658), _e661), 0f);
    let _e666 = v_6;
    v_6 = (_e666 + step(_e652, _e663.x));
    let _e668 = radius;
    offset_5 = (vec2<f32>(0.473f, -0.48f) * _e668);
    let _e670 = uv_5;
    let _e671 = offset_5;
    let _e673 = lo_4;
    let _e674 = hi_4;
    q_7 = clamp((_e670 + _e671), _e673, _e674);
    let _e676 = z_1;
    let _e677 = slope;
    let _e678 = offset_5;
    let _e680 = limit_1;
    let _e682 = limit_1;
    plane_5 = (_e676 + clamp(dot(_e677, _e678), -(_e680), _e682));
    let _e685 = plane_5;
    let _e686 = (*i_5);
    let _e689 = q_7[0u];
    let _e691 = count_2;
    let _e694 = q_7[1u];
    let _e696 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e686) + _e689) / _e691), _e694), 0f);
    let _e699 = v_6;
    v_6 = (_e699 + step(_e685, _e696.x));
    let _e701 = radius;
    offset_6 = (vec2<f32>(0.519f, 0.767f) * _e701);
    let _e703 = uv_5;
    let _e704 = offset_6;
    let _e706 = lo_4;
    let _e707 = hi_4;
    q_8 = clamp((_e703 + _e704), _e706, _e707);
    let _e709 = z_1;
    let _e710 = slope;
    let _e711 = offset_6;
    let _e713 = limit_1;
    let _e715 = limit_1;
    plane_6 = (_e709 + clamp(dot(_e710, _e711), -(_e713), _e715));
    let _e718 = plane_6;
    let _e719 = (*i_5);
    let _e722 = q_8[0u];
    let _e724 = count_2;
    let _e727 = q_8[1u];
    let _e729 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e719) + _e722) / _e724), _e727), 0f);
    let _e732 = v_6;
    v_6 = (_e732 + step(_e718, _e729.x));
    let _e734 = radius;
    offset_7 = (vec2<f32>(0.185f, -0.893f) * _e734);
    let _e736 = uv_5;
    let _e737 = offset_7;
    let _e739 = lo_4;
    let _e740 = hi_4;
    q_9 = clamp((_e736 + _e737), _e739, _e740);
    let _e742 = z_1;
    let _e743 = slope;
    let _e744 = offset_7;
    let _e746 = limit_1;
    let _e748 = limit_1;
    plane_7 = (_e742 + clamp(dot(_e743, _e744), -(_e746), _e748));
    let _e751 = plane_7;
    let _e752 = (*i_5);
    let _e755 = q_9[0u];
    let _e757 = count_2;
    let _e760 = q_9[1u];
    let _e762 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e752) + _e755) / _e757), _e760), 0f);
    let _e765 = v_6;
    v_6 = (_e765 + step(_e751, _e762.x));
    let _e767 = radius;
    offset_8 = (vec2<f32>(0.507f, 0.064f) * _e767);
    let _e769 = uv_5;
    let _e770 = offset_8;
    let _e772 = lo_4;
    let _e773 = hi_4;
    q_10 = clamp((_e769 + _e770), _e772, _e773);
    let _e775 = z_1;
    let _e776 = slope;
    let _e777 = offset_8;
    let _e779 = limit_1;
    let _e781 = limit_1;
    plane_8 = (_e775 + clamp(dot(_e776, _e777), -(_e779), _e781));
    let _e784 = plane_8;
    let _e785 = (*i_5);
    let _e788 = q_10[0u];
    let _e790 = count_2;
    let _e793 = q_10[1u];
    let _e795 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e785) + _e788) / _e790), _e793), 0f);
    let _e798 = v_6;
    v_6 = (_e798 + step(_e784, _e795.x));
    let _e800 = radius;
    offset_9 = (vec2<f32>(0.896f, 0.412f) * _e800);
    let _e802 = uv_5;
    let _e803 = offset_9;
    let _e805 = lo_4;
    let _e806 = hi_4;
    q_11 = clamp((_e802 + _e803), _e805, _e806);
    let _e808 = z_1;
    let _e809 = slope;
    let _e810 = offset_9;
    let _e812 = limit_1;
    let _e814 = limit_1;
    plane_9 = (_e808 + clamp(dot(_e809, _e810), -(_e812), _e814));
    let _e817 = plane_9;
    let _e818 = (*i_5);
    let _e821 = q_11[0u];
    let _e823 = count_2;
    let _e826 = q_11[1u];
    let _e828 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e818) + _e821) / _e823), _e826), 0f);
    let _e831 = v_6;
    v_6 = (_e831 + step(_e817, _e828.x));
    let _e833 = radius;
    offset_10 = (vec2<f32>(-0.322f, -0.933f) * _e833);
    let _e835 = uv_5;
    let _e836 = offset_10;
    let _e838 = lo_4;
    let _e839 = hi_4;
    q_12 = clamp((_e835 + _e836), _e838, _e839);
    let _e841 = z_1;
    let _e842 = slope;
    let _e843 = offset_10;
    let _e845 = limit_1;
    let _e847 = limit_1;
    plane_10 = (_e841 + clamp(dot(_e842, _e843), -(_e845), _e847));
    let _e850 = plane_10;
    let _e851 = (*i_5);
    let _e854 = q_12[0u];
    let _e856 = count_2;
    let _e859 = q_12[1u];
    let _e861 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e851) + _e854) / _e856), _e859), 0f);
    let _e864 = v_6;
    v_6 = (_e864 + step(_e850, _e861.x));
    let _e866 = radius;
    offset_11 = (vec2<f32>(-0.792f, -0.598f) * _e866);
    let _e868 = uv_5;
    let _e869 = offset_11;
    let _e871 = lo_4;
    let _e872 = hi_4;
    q_13 = clamp((_e868 + _e869), _e871, _e872);
    let _e874 = z_1;
    let _e875 = slope;
    let _e876 = offset_11;
    let _e878 = limit_1;
    let _e880 = limit_1;
    plane_11 = (_e874 + clamp(dot(_e875, _e876), -(_e878), _e880));
    let _e883 = plane_11;
    let _e884 = (*i_5);
    let _e887 = q_13[0u];
    let _e889 = count_2;
    let _e892 = q_13[1u];
    let _e894 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e884) + _e887) / _e889), _e892), 0f);
    let _e897 = v_6;
    v_6 = (_e897 + step(_e883, _e894.x));
    let _e899 = v_6;
    return (_e899 / 12f);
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
    var local_14: f32;
    var local_15: f32;
    var param_100: i32;
    var param_101: vec3<f32>;
    var param_102: vec3<f32>;
    var param_103: vec3<f32>;
    var param_104: vec3<f32>;

    let _e317 = (*p_7);
    let _e319 = unnamed_1.camera;
    let _e323 = unnamed.cascadeView;
    depth = dot((_e317 - _e319.xyz), _e323.xyz);
    let _e328 = unnamed.cascadeView[3u];
    count_3 = i32(_e328);
    let _e332 = unnamed.cascadeSettings[3u];
    previous_1 = _e332;
    i_6 = 0i;
    loop {
        let _e333 = i_6;
        if (_e333 < 4i) {
            let _e335 = i_6;
            let _e336 = count_3;
            if (_e335 >= _e336) {
                break;
            }
            let _e338 = i_6;
            let _e341 = unnamed.cascadeSplits[_e338];
            split = _e341;
            let _e342 = depth;
            let _e343 = split;
            if (_e342 <= _e343) {
                let _e345 = i_6;
                param_95 = _e345;
                let _e346 = (*p_7);
                param_96 = _e346;
                let _e347 = (*n_10);
                param_97 = _e347;
                let _e348 = (*dpdx_1);
                param_98 = _e348;
                let _e349 = (*dpdy_1);
                param_99 = _e349;
                let _e350 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_95), (&param_96), (&param_97), (&param_98), (&param_99));
                v_7 = _e350;
                let _e351 = split;
                let _e352 = previous_1;
                let _e356 = unnamed.cascadeSettings[0u];
                band = ((_e351 - _e352) * _e356);
                let _e358 = band;
                if (_e358 > 0f) {
                    let _e360 = split;
                    let _e361 = band;
                    let _e363 = split;
                    let _e364 = depth;
                    local_14 = smoothstep((_e360 - _e361), _e363, _e364);
                } else {
                    local_14 = 0f;
                }
                let _e366 = local_14;
                f_5 = _e366;
                let _e367 = f_5;
                if (_e367 > 0f) {
                    let _e369 = v_7;
                    let _e370 = i_6;
                    let _e372 = count_3;
                    if ((_e370 + 1i) < _e372) {
                        let _e374 = i_6;
                        param_100 = (_e374 + 1i);
                        let _e376 = (*p_7);
                        param_101 = _e376;
                        let _e377 = (*n_10);
                        param_102 = _e377;
                        let _e378 = (*dpdx_1);
                        param_103 = _e378;
                        let _e379 = (*dpdy_1);
                        param_104 = _e379;
                        let _e380 = cascadeVisibility_u0028_i1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_100), (&param_101), (&param_102), (&param_103), (&param_104));
                        local_15 = _e380;
                    } else {
                        local_15 = 1f;
                    }
                    let _e381 = local_15;
                    let _e382 = f_5;
                    v_7 = mix(_e369, _e381, _e382);
                }
                let _e384 = v_7;
                return _e384;
            }
            let _e385 = split;
            previous_1 = _e385;
            continue;
        } else {
            break;
        }
        continuing {
            let _e386 = i_6;
            i_6 = (_e386 + 1i);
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

    let _e301 = (*p_8);
    let _e303 = (*p_8);
    edge_2 = min(_e301.xy, (vec2(1f) - _e303.xy));
    let _e309 = edge_2[0u];
    let _e311 = edge_2[1u];
    fade_1 = smoothstep(0f, 0.065f, min(_e309, _e311));
    let _e314 = fade_1;
    let _e315 = (_e314 == 0f);
    phi_401_ = _e315;
    if !(_e315) {
        let _e318 = (*p_8)[2u];
        phi_401_ = (_e318 < 0f);
    }
    let _e321 = phi_401_;
    phi_408_ = _e321;
    if !(_e321) {
        let _e324 = (*p_8)[2u];
        phi_408_ = (_e324 > 1f);
    }
    let _e327 = phi_408_;
    if _e327 {
        return 1f;
    }
    let _e328 = textureDimensions(shadowMapTexture, 0i);
    d_7 = (vec2(0.78f) / vec2<f32>(vec2<i32>(_e328)));
    let _e334 = (*p_8)[2u];
    z_2 = (_e334 - 0.00024f);
    let _e336 = z_2;
    let _e337 = (*p_8);
    let _e339 = textureSample(shadowMapTexture, shadowMapSampler, _e337.xy);
    v_8 = step(_e336, _e339.x);
    let _e342 = d_7;
    a_3 = (_e342 * vec2<f32>(0.53f, 1.23f));
    let _e344 = d_7;
    b_1 = (_e344 * vec2<f32>(1.23f, -0.53f));
    let _e346 = z_2;
    let _e347 = (*p_8);
    let _e349 = a_3;
    let _e351 = textureSample(shadowMapTexture, shadowMapSampler, (_e347.xy + _e349));
    let _e354 = z_2;
    let _e355 = (*p_8);
    let _e357 = a_3;
    let _e359 = textureSample(shadowMapTexture, shadowMapSampler, (_e355.xy - _e357));
    let _e363 = v_8;
    v_8 = (_e363 + (step(_e346, _e351.x) + step(_e354, _e359.x)));
    let _e365 = z_2;
    let _e366 = (*p_8);
    let _e368 = b_1;
    let _e370 = textureSample(shadowMapTexture, shadowMapSampler, (_e366.xy + _e368));
    let _e373 = z_2;
    let _e374 = (*p_8);
    let _e376 = b_1;
    let _e378 = textureSample(shadowMapTexture, shadowMapSampler, (_e374.xy - _e376));
    let _e382 = v_8;
    v_8 = (_e382 + (step(_e365, _e370.x) + step(_e373, _e378.x)));
    let _e384 = v_8;
    let _e386 = fade_1;
    return mix(1f, (_e384 * 0.2f), _e386);
}

fn hash21_u0028_vf2_u003b(p_9: ptr<function, vec2<f32>>) -> f32 {
    var a_4: vec3<f32>;

    let _e295 = (*p_9);
    a_4 = fract((_e295.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e299 = a_4;
    let _e300 = a_4;
    let _e305 = a_4;
    a_4 = (_e305 + vec3(dot(_e299, (_e300.yzx + vec3(33.33f)))));
    let _e309 = a_4[0u];
    let _e311 = a_4[1u];
    let _e314 = a_4[2u];
    return fract(((_e309 + _e311) * _e314));
}

fn noise2_u0028_vf2_u003b(p_10: ptr<function, vec2<f32>>) -> f32 {
    var q_14: vec2<f32>;
    var f_6: vec2<f32>;
    var param_105: vec2<f32>;
    var param_106: vec2<f32>;
    var param_107: vec2<f32>;
    var param_108: vec2<f32>;

    let _e300 = (*p_10);
    q_14 = floor(_e300);
    let _e302 = (*p_10);
    f_6 = fract(_e302);
    let _e304 = f_6;
    let _e305 = f_6;
    let _e307 = f_6;
    f_6 = ((_e304 * _e305) * (vec2(3f) - (_e307 * 2f)));
    let _e312 = q_14;
    param_105 = _e312;
    let _e313 = hash21_u0028_vf2_u003b((&param_105));
    let _e314 = q_14;
    param_106 = (_e314 + vec2<f32>(1f, 0f));
    let _e316 = hash21_u0028_vf2_u003b((&param_106));
    let _e318 = f_6[0u];
    let _e320 = q_14;
    param_107 = (_e320 + vec2<f32>(0f, 1f));
    let _e322 = hash21_u0028_vf2_u003b((&param_107));
    let _e323 = q_14;
    param_108 = (_e323 + vec2<f32>(1f, 1f));
    let _e325 = hash21_u0028_vf2_u003b((&param_108));
    let _e327 = f_6[0u];
    let _e330 = f_6[1u];
    return mix(mix(_e313, _e316, _e318), mix(_e322, _e325, _e327), _e330);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time: ptr<function, f32>, layer_4: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_11: vec2<f32>;
    var n_11: f32;
    var param_109: vec2<f32>;
    var param_110: vec2<f32>;
    var param_111: vec2<f32>;

    let _e302 = (*xz);
    let _e303 = (*motion);
    let _e305 = (*time);
    let _e309 = (*motion)[2u];
    p_11 = ((_e302 - (_e303.xy * _e305)) / vec2(_e309));
    let _e312 = p_11;
    param_109 = _e312;
    let _e313 = noise2_u0028_vf2_u003b((&param_109));
    let _e315 = p_11;
    param_110 = ((_e315 * 2.03f) + vec2(7.1f));
    let _e319 = noise2_u0028_vf2_u003b((&param_110));
    let _e322 = p_11;
    param_111 = ((_e322 * 4.11f) + vec2(2.3f));
    let _e326 = noise2_u0028_vf2_u003b((&param_111));
    n_11 = (((0.5f * _e313) + (0.3f * _e319)) + (0.2f * _e326));
    let _e330 = (*layer_4)[2u];
    let _e334 = (*layer_4)[2u];
    let _e337 = n_11;
    return smoothstep(((1f - _e330) - 0.12f), ((1f - _e334) + 0.12f), _e337);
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
        let _e306 = (*layer_5)[1u];
        phi_1840_ = (_e306 <= 0f);
    }
    let _e309 = phi_1840_;
    phi_1847_ = _e309;
    if !(_e309) {
        let _e312 = (*motion_1)[3u];
        phi_1847_ = (_e312 <= 0f);
    }
    let _e315 = phi_1847_;
    phi_1854_ = _e315;
    if !(_e315) {
        let _e318 = (*l_2)[1u];
        phi_1854_ = (_e318 <= 0.01f);
    }
    let _e321 = phi_1854_;
    if _e321 {
        return 1f;
    }
    let _e323 = (*layer_5)[0u];
    let _e325 = (*layer_5)[1u];
    let _e329 = (*p_12)[1u];
    let _e332 = (*l_2)[1u];
    t_2 = (((_e323 + (0.5f * _e325)) - _e329) / _e332);
    let _e334 = t_2;
    if (_e334 <= 0f) {
        return 1f;
    }
    let _e336 = (*p_12);
    let _e338 = (*l_2);
    let _e340 = t_2;
    param_112 = (_e336.xz + (_e338.xz * _e340));
    let _e343 = (*time_1);
    param_113 = _e343;
    let _e344 = (*layer_5);
    param_114 = _e344;
    let _e345 = (*motion_1);
    param_115 = _e345;
    let _e346 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_112), (&param_113), (&param_114), (&param_115));
    let _e348 = (*layer_5)[3u];
    let _e351 = (*layer_5)[1u];
    let _e355 = (*l_2)[1u];
    depth_1 = ((((_e346 * _e348) * _e351) * 0.6f) / _e355);
    let _e357 = depth_1;
    let _e361 = (*motion_1)[3u];
    return mix(1f, exp(-(_e357)), _e361);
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
    var local_16: vec3<f32>;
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

    let _e331 = unnamed_1.sun;
    param_116 = _e331.xyz;
    param_117 = vec3<f32>(0f, 0f, 0f);
    let _e333 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_116), (&param_117));
    l_3 = _e333;
    let _e334 = world;
    param_118 = _e334;
    let _e335 = l_3;
    param_119 = _e335;
    let _e338 = unnamed_1.camera[3u];
    param_120 = _e338;
    let _e340 = unnamed.cloudLayer;
    param_121 = _e340;
    let _e342 = unnamed.cloudMotion;
    param_122 = _e342;
    let _e343 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_118), (&param_119), (&param_120), (&param_121), (&param_122));
    clouds = _e343;
    phi_1960_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e347 = unnamed.cascadeView[3u];
        phi_1960_ = (_e347 < 0.5f);
    }
    let _e350 = phi_1960_;
    if _e350 {
        let _e352 = unnamed_1.drawLightProjection;
        let _e353 = world;
        let _e354 = surfaceNormal;
        let _e356 = (_e353 + (_e354 * 0.022f));
        shadowCoord = (_e352 * vec4<f32>(_e356.x, _e356.y, _e356.z, 1f)).xyz;
        let _e363 = shadowCoord;
        let _e367 = ((_e363.xy * vec2<f32>(0.5f, -0.5f)) + vec2(0.5f));
        shadowCoord[0u] = _e367.x;
        shadowCoord[1u] = _e367.y;
        let _e372 = (*through);
        if (_e372 > 0f) {
            let _e374 = shadowCoord;
            let _e376 = unnamed_1.drawLightProjection;
            let _e377 = l_3;
            let _e378 = (*through);
            let _e379 = (_e377 * _e378);
            param_123 = (_e374 + ((_e376 * vec4<f32>(_e379.x, _e379.y, _e379.z, 0f)).xyz * vec3<f32>(0.5f, -0.5f, 1f)));
            let _e388 = visibility_u0028_vf3_u003b((&param_123));
            let _e389 = clouds;
            return (_e388 * _e389);
        }
        let _e391 = shadowCoord;
        param_124 = _e391;
        let _e392 = visibility_u0028_vf3_u003b((&param_124));
        let _e393 = clouds;
        return (_e392 * _e393);
    }
    let _e395 = (*n_12);
    let _e396 = l_3;
    if (dot(_e395, _e396) < 0f) {
        let _e399 = (*n_12);
        local_16 = -(_e399);
    } else {
        let _e401 = (*n_12);
        local_16 = _e401;
    }
    let _e402 = local_16;
    b_2 = _e402;
    let _e403 = (*through);
    if (_e403 > 0f) {
        let _e405 = world;
        let _e406 = l_3;
        let _e407 = (*through);
        param_125 = (_e405 + (_e406 * _e407));
        let _e410 = b_2;
        param_126 = _e410;
        let _e411 = (*dpdx_2);
        param_127 = _e411;
        let _e412 = (*dpdy_2);
        param_128 = _e412;
        let _e413 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_125), (&param_126), (&param_127), (&param_128));
        let _e414 = clouds;
        return (_e413 * _e414);
    }
    let _e416 = world;
    param_129 = _e416;
    let _e417 = b_2;
    param_130 = _e417;
    let _e418 = (*dpdx_2);
    param_131 = _e418;
    let _e419 = (*dpdy_2);
    param_132 = _e419;
    let _e420 = cascadedVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_129), (&param_130), (&param_131), (&param_132));
    let _e421 = clouds;
    return (_e420 * _e421);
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
    var local_17: vec2<f32>;

    slope_1 = vec2<f32>(0f, 0f);
    layer_6 = 0i;
    loop {
        let _e309 = layer_6;
        if (_e309 < 2i) {
            let _e311 = (*xz_1);
            let _e313 = layer_6;
            let _e316 = layer_6;
            p_13 = ((_e311 * 3.1f) + vec2<f32>((f32(_e313) * 17.3f), (f32(_e316) * 7.9f)));
            let _e321 = p_13;
            cell_2 = floor(_e321);
            let _e323 = cell_2;
            let _e324 = layer_6;
            param_143 = (_e323 + vec2((f32(_e324) * 31f)));
            let _e329 = hash21_u0028_vf2_u003b((&param_143));
            seed = _e329;
            let _e330 = cell_2;
            let _e333 = seed;
            let _e334 = cell_2;
            param_144 = (_e334 + vec2(5.7f));
            let _e337 = hash21_u0028_vf2_u003b((&param_144));
            center_1 = ((_e330 + vec2(0.25f)) + (vec2<f32>(_e333, _e337) * 0.5f));
            let _e341 = (*time_2);
            let _e343 = seed;
            age = fract(((_e341 * 1.1f) + (_e343 * 7.3f)));
            let _e347 = p_13;
            let _e348 = center_1;
            d_8 = (_e347 - _e348);
            let _e350 = d_8;
            r_3 = length(_e350);
            let _e352 = r_3;
            let _e353 = age;
            ring = (_e352 - (_e353 * 0.45f));
            let _e356 = ring;
            let _e359 = ring;
            let _e361 = ring;
            let _e366 = age;
            wave = ((sin((_e356 * 42f)) * exp(((-(_e359) * _e361) * 160f))) * (1f - _e366));
            let _e369 = r_3;
            if (_e369 > 0.0001f) {
                let _e371 = d_8;
                let _e372 = r_3;
                let _e375 = wave;
                local_17 = ((_e371 / vec2(_e372)) * _e375);
            } else {
                local_17 = vec2<f32>(0f, 0f);
            }
            let _e377 = local_17;
            let _e378 = slope_1;
            slope_1 = (_e378 + _e377);
            continue;
        } else {
            break;
        }
        continuing {
            let _e380 = layer_6;
            layer_6 = (_e380 + 1i);
        }
    }
    let _e382 = slope_1;
    return (_e382 * 0.5f);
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
    var local_18: vec2<f32>;
    var param_155: vec2<f32>;
    var param_156: f32;
    var level: f32;
    var lying: f32;
    var param_157: vec2<f32>;

    let _e327 = world;
    param_145 = _e327;
    let _e328 = shelterCover_u0028_vf3_u003b((&param_145));
    boxes = _e328;
    let _e329 = boxes;
    let _e330 = world;
    param_146 = _e330;
    let _e331 = (*geometric);
    param_147 = _e331;
    param_148 = 0i;
    let _e332 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_146), (&param_147), (&param_148));
    cover_2 = max(_e329, _e332);
    let _e337 = unnamed.weatherData[0i][0u];
    let _e341 = unnamed.weatherData[1i][0u];
    let _e342 = cover_2;
    wet = mix(_e337, _e341, _e342);
    snow = 0f;
    let _e347 = unnamed.weatherData[0i][2u];
    let _e351 = unnamed.weatherData[1i][1u];
    if ((_e347 + _e351) > 0f) {
        let _e357 = unnamed.weatherData[0i][2u];
        let _e361 = unnamed.weatherData[1i][1u];
        let _e362 = boxes;
        let _e363 = world;
        param_149 = _e363;
        let _e364 = (*geometric);
        param_150 = _e364;
        param_151 = 1i;
        let _e365 = mapCover_u0028_vf3_u003b_vf3_u003b_i1_u003b((&param_149), (&param_150), (&param_151));
        snow = mix(_e357, _e361, max(_e362, _e365));
    }
    let _e371 = unnamed.weatherData[0i][1u];
    let _e372 = cover_2;
    puddles = (_e371 * (1f - _e372));
    let _e378 = unnamed.weatherData[20i][3u];
    let _e379 = cover_2;
    rings = (_e378 * (1f - _e379));
    let _e383 = (*geometric)[1u];
    up = clamp(_e383, 0f, 1f);
    let _e385 = world;
    let _e390 = unnamed.weatherData[2i][3u];
    xz_2 = (_e385.xz / vec2(max(_e390, 0.001f)));
    let _e394 = xz_2;
    param_152 = _e394;
    let _e395 = noise2_u0028_vf2_u003b((&param_152));
    let _e397 = xz_2;
    param_153 = ((_e397 * 2.7f) + vec2(3.1f));
    let _e401 = noise2_u0028_vf2_u003b((&param_153));
    let _e404 = xz_2;
    param_154 = ((_e404 * 7.3f) + vec2(1.7f));
    let _e408 = noise2_u0028_vf2_u003b((&param_154));
    pattern = (((0.62f * _e395) + (0.26f * _e401)) + (0.12f * _e408));
    let _e411 = wet;
    if (_e411 > 0f) {
        let _e413 = wet;
        let _e414 = up;
        let _e418 = pattern;
        w_1 = ((_e413 * (0.45f + (0.55f * _e414))) * (0.85f + (0.3f * _e418)));
        let _e422 = w_1;
        w_1 = clamp(_e422, 0f, 1f);
        let _e424 = w_1;
        let _e426 = (*metallic_3);
        let _e430 = (*base_4);
        (*base_4) = (_e430 * (1f - ((0.5f * _e424) * (1f - _e426))));
        let _e432 = (*roughness_5);
        let _e433 = (*roughness_5);
        let _e435 = w_1;
        (*roughness_5) = mix(_e432, min(_e433, 0.12f), _e435);
    }
    let _e437 = puddles;
    let _e439 = up;
    if ((_e437 > 0f) && (_e439 > 0.9f)) {
        let _e442 = puddles;
        let _e445 = puddles;
        let _e448 = pattern;
        let _e451 = up;
        water = (smoothstep(((1f - _e442) - 0.04f), ((1f - _e445) + 0.04f), (1f - _e448)) * smoothstep(0.9f, 0.97f, _e451));
        let _e454 = water;
        let _e456 = (*metallic_3);
        let _e460 = (*base_4);
        (*base_4) = (_e460 * (1f - ((0.35f * _e454) * (1f - _e456))));
        let _e462 = (*metallic_3);
        let _e463 = water;
        (*metallic_3) = mix(_e462, 0f, _e463);
        let _e465 = (*roughness_5);
        let _e466 = water;
        (*roughness_5) = mix(_e465, 0.02f, _e466);
        let _e468 = (*ao_2);
        let _e469 = water;
        (*ao_2) = mix(_e468, 1f, _e469);
        let _e471 = rings;
        if (_e471 > 0f) {
            let _e473 = rings;
            let _e474 = world;
            param_155 = _e474.xz;
            let _e478 = unnamed_1.camera[3u];
            param_156 = _e478;
            let _e479 = ripples_u0028_vf2_u003b_f1_u003b((&param_155), (&param_156));
            local_18 = (_e479 * _e473);
        } else {
            local_18 = vec2<f32>(0f, 0f);
        }
        let _e481 = local_18;
        slope_2 = _e481;
        let _e482 = (*n_13);
        let _e484 = slope_2[0u];
        let _e487 = slope_2[1u];
        let _e491 = water;
        (*n_13) = normalize(mix(_e482, normalize(vec3<f32>(-(_e484), 1f, -(_e487))), vec3(_e491)));
    }
    let _e495 = snow;
    if (_e495 > 0f) {
        let _e497 = up;
        level = smoothstep(0.1f, 0.7f, _e497);
        let _e499 = level;
        let _e500 = snow;
        let _e503 = snow;
        let _e506 = pattern;
        let _e509 = world;
        param_157 = (_e509.xz * 9.1f);
        let _e512 = noise2_u0028_vf2_u003b((&param_157));
        lying = (_e499 * smoothstep(((1f - _e500) - 0.1f), ((1f - _e503) + 0.1f), ((1f - (0.5f * _e506)) - (0.5f * _e512))));
        let _e517 = lying;
        snowCover = _e517;
        let _e518 = (*base_4);
        let _e519 = lying;
        (*base_4) = mix(_e518, vec3<f32>(0.88f, 0.9f, 0.93f), vec3(_e519));
        let _e522 = (*metallic_3);
        let _e523 = lying;
        (*metallic_3) = mix(_e522, 0f, _e523);
        let _e525 = (*roughness_5);
        let _e526 = lying;
        (*roughness_5) = mix(_e525, 0.7f, _e526);
        let _e528 = (*ao_2);
        let _e529 = lying;
        (*ao_2) = mix(_e528, 1f, _e529);
        let _e531 = (*n_13);
        let _e532 = (*geometric);
        let _e533 = lying;
        (*n_13) = normalize(mix(_e531, _e532, vec3(_e533)));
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
    var local_19: vec3<f32>;
    var param_158: vec3<f32>;
    var param_159: vec3<f32>;

    let _e308 = world;
    let _e309 = dpdx(_e308);
    dx = _e309;
    let _e310 = world;
    let _e311 = dpdy(_e310);
    dy = _e311;
    let _e312 = coord;
    let _e313 = dpdx(_e312);
    uvX = _e313;
    let _e314 = coord;
    let _e315 = dpdy(_e314);
    uvY = _e315;
    let _e317 = uvX[0u];
    let _e319 = uvY[1u];
    let _e322 = uvX[1u];
    let _e324 = uvY[0u];
    det_1 = ((_e317 * _e319) - (_e322 * _e324));
    let _e327 = det_1;
    let _e328 = det_1;
    let _e330 = uvX;
    let _e331 = uvX;
    let _e334 = uvY;
    let _e335 = uvY;
    if ((_e327 * _e328) <= ((0.0000000001f * dot(_e330, _e331)) * dot(_e334, _e335))) {
        let _e339 = (*n_14);
        return _e339;
    }
    let _e340 = dx;
    let _e342 = uvY[1u];
    let _e344 = dy;
    let _e346 = uvX[1u];
    let _e349 = det_1;
    du = (((_e340 * _e342) - (_e344 * _e346)) * sign(_e349));
    let _e352 = dy;
    let _e354 = uvX[0u];
    let _e356 = dx;
    let _e358 = uvY[0u];
    let _e361 = det_1;
    dv = (((_e352 * _e354) - (_e356 * _e358)) * sign(_e361));
    let _e364 = du;
    let _e365 = (*n_14);
    let _e366 = (*n_14);
    let _e367 = du;
    tangent = (_e364 - (_e365 * dot(_e366, _e367)));
    let _e371 = tangent;
    let _e372 = tangent;
    let _e374 = du;
    let _e375 = du;
    if (dot(_e371, _e372) <= (0.0000000001f * dot(_e374, _e375))) {
        let _e379 = (*n_14);
        return _e379;
    }
    let _e380 = tangent;
    tangent = normalize(_e380);
    let _e382 = (*n_14);
    let _e383 = tangent;
    bitangent = cross(_e382, _e383);
    let _e385 = bitangent;
    let _e386 = dv;
    handedness = dot(_e385, _e386);
    let _e388 = handedness;
    let _e389 = handedness;
    let _e391 = dv;
    let _e392 = dv;
    if ((_e388 * _e389) <= (0.0000000001f * dot(_e391, _e392))) {
        let _e396 = (*n_14);
        return _e396;
    }
    let _e397 = (*sampleRGB);
    local_19 = ((_e397 * 2f) - vec3(1f));
    let _e403 = unnamed_1.emissionNormal[3u];
    let _e404 = local_19;
    let _e406 = (_e404.xy * _e403);
    local_19[0u] = _e406.x;
    local_19[1u] = _e406.y;
    let _e411 = tangent;
    let _e413 = local_19[0u];
    let _e415 = bitangent;
    let _e416 = handedness;
    let _e420 = local_19[1u];
    let _e423 = (*n_14);
    let _e425 = local_19[2u];
    param_158 = (((_e411 * _e413) + ((_e415 * sign(_e416)) * _e420)) + (_e423 * _e425));
    let _e428 = (*n_14);
    param_159 = _e428;
    let _e429 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_158), (&param_159));
    return _e429;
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
    var local_20: f32;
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
    var local_21: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_192: i32;
    var entry: vec2<f32>;
    var local_22: vec2<f32>;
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
    var phi_5786_: bool;
    var phi_5874_: bool;
    var phi_5882_: bool;
    var phi_5890_: bool;
    var phi_5905_: bool;

    let _e437 = unnamed_1.baseFactor;
    let _e438 = albedo;
    base_5 = (_e437 * _e438);
    let _e441 = unnamed_1.emissionNormal;
    emission = _e441.xyz;
    orm = vec3<f32>(1f, 1f, 1f);
    let _e443 = surfaceNormal;
    param_160 = _e443;
    param_161 = vec3<f32>(0f, 1f, 0f);
    let _e444 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_160), (&param_161));
    n_15 = _e444;
    let _e445 = cardWorld_1;
    let _e446 = dpdx(_e445);
    dpdx_3 = _e446;
    let _e447 = cardWorld_1;
    let _e448 = dpdy(_e447);
    dpdy_3 = _e448;
    let _e450 = gl_FragCoord_1[2u];
    let _e451 = dpdx(_e450);
    let _e453 = gl_FragCoord_1[2u];
    let _e454 = dpdy(_e453);
    depthSlope_1 = vec2<f32>(_e451, _e454);
    let _e457 = metalRoughOcclusion[3u];
    if (_e457 > 0.5f) {
        let _e459 = mapRegion;
        tile_3 = (_e459.zw * 0.5f);
        let _e462 = textureDimensions(atlasTexture, 0i);
        edge_3 = (vec2(0.5f) / vec2<f32>(vec2<i32>(_e462)));
        let _e467 = mapRegion;
        let _e469 = coord;
        let _e470 = tile_3;
        let _e472 = edge_3;
        let _e473 = edge_3;
        let _e474 = tile_3;
        let _e475 = edge_3;
        uv_6 = (_e467.xy + clamp((_e469 * _e470), _e472, max(_e473, (_e474 - _e475))));
        let _e480 = uv_6;
        let _e481 = textureSample(atlasTexture, atlasSampler, _e480);
        colorMap = _e481;
        let _e482 = colorMap;
        param_162 = _e482.xyz;
        let _e484 = srgbToLinear_u0028_vf3_u003b((&param_162));
        let _e486 = colorMap[3u];
        let _e491 = base_5;
        base_5 = (_e491 * vec4<f32>(_e484.x, _e484.y, _e484.z, _e486));
        let _e493 = uv_6;
        let _e495 = tile_3[0u];
        let _e498 = textureSample(atlasTexture, atlasSampler, (_e493 + vec2<f32>(_e495, 0f)));
        let _e499 = n_15;
        param_163 = _e499;
        param_164 = _e498.xyz;
        let _e501 = mappedNormal_u0028_vf3_u003b_vf3_u003b((&param_163), (&param_164));
        n_15 = _e501;
        let _e502 = uv_6;
        let _e504 = tile_3[1u];
        let _e507 = textureSample(atlasTexture, atlasSampler, (_e502 + vec2<f32>(0f, _e504)));
        orm = _e507.xyz;
        let _e509 = uv_6;
        let _e510 = tile_3;
        let _e512 = textureSample(atlasTexture, atlasSampler, (_e509 + _e510));
        param_165 = _e512.xyz;
        let _e514 = srgbToLinear_u0028_vf3_u003b((&param_165));
        let _e515 = emission;
        emission = (_e515 * _e514);
    }
    let _e517 = bakedMaterial;
    orm = _e517.xyz;
    let _e520 = metalRoughOcclusion[0u];
    let _e522 = orm[2u];
    metallic_4 = clamp((_e520 * _e522), 0f, 1f);
    let _e526 = metalRoughOcclusion[1u];
    let _e528 = orm[1u];
    roughness_6 = clamp((_e526 * _e528), 0.045f, 1f);
    let _e532 = orm[0u];
    let _e534 = metalRoughOcclusion[2u];
    ao_3 = mix(1f, _e532, _e534);
    let _e537 = unnamed_1.drawThin;
    thin = _e537.xyz;
    let _e540 = bakedMaterial[3u];
    let _e541 = thin;
    thin = (_e541 * _e540);
    let _e546 = unnamed.weatherData[1i][3u];
    let _e547 = (_e546 > 0f);
    phi_5786_ = _e547;
    if !(_e547) {
        let _e551 = unnamed.weatherData[0i];
        let _e554 = unnamed.weatherData[0i];
        let _e559 = unnamed.weatherData[1i][0u];
        let _e564 = unnamed.weatherData[1i][1u];
        phi_5786_ = (((dot(_e551, _e554) + _e559) + _e564) > 0f);
    }
    let _e568 = phi_5786_;
    weather = _e568;
    if NO_WEATHER {
        weather = false;
    }
    let _e569 = weather;
    if _e569 {
        let _e570 = base_5;
        b_3 = _e570.xyz;
        let _e572 = surfaceNormal;
        param_166 = _e572;
        param_167 = vec3<f32>(0f, 1f, 0f);
        let _e573 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_166), (&param_167));
        let _e574 = b_3;
        param_168 = _e574;
        let _e575 = metallic_4;
        param_169 = _e575;
        let _e576 = roughness_6;
        param_170 = _e576;
        let _e577 = ao_3;
        param_171 = _e577;
        let _e578 = n_15;
        param_172 = _e578;
        param_173 = _e573;
        applyWeather_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_168), (&param_169), (&param_170), (&param_171), (&param_172), (&param_173));
        let _e579 = param_168;
        b_3 = _e579;
        let _e580 = param_169;
        metallic_4 = _e580;
        let _e581 = param_170;
        roughness_6 = _e581;
        let _e582 = param_171;
        ao_3 = _e582;
        let _e583 = param_172;
        n_15 = _e583;
        let _e584 = b_3;
        base_5[0u] = _e584.x;
        base_5[1u] = _e584.y;
        base_5[2u] = _e584.z;
    }
    let _e591 = base_5;
    shadedBase = _e591.xyz;
    let _e593 = metallic_4;
    let _e595 = snowCover;
    let _e598 = thin;
    thin = (_e598 * ((1f - _e593) * (1f - _e595)));
    let _e600 = thin;
    translucent = any((_e600 > vec3<f32>(0f, 0f, 0f)));
    let _e603 = shadedBase;
    let _e604 = thin;
    let _e609 = shadedBase;
    shadedBase = (_e609 / max(vec3<f32>(1f, 1f, 1f), (_e603 * (vec3(1f) + _e604))));
    let _e611 = shadedBase;
    let _e612 = thin;
    farBase = (_e611 * _e612);
    let _e615 = unnamed_1.camera;
    let _e617 = world;
    param_174 = (_e615.xyz - _e617);
    let _e619 = n_15;
    param_175 = _e619;
    let _e620 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_174), (&param_175));
    v_9 = _e620;
    let _e622 = unnamed_1.sun;
    param_176 = _e622.xyz;
    param_177 = vec3<f32>(0f, 0f, 0f);
    let _e624 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_176), (&param_177));
    l_4 = _e624;
    shadow_1 = 1f;
    direct_1 = vec3<f32>(0f, 0f, 0f);
    phi_5874_ = NO_CASCADES;
    if !(NO_CASCADES) {
        let _e628 = unnamed.cascadeView[3u];
        phi_5874_ = (_e628 < 0.5f);
    }
    let _e631 = phi_5874_;
    phi_5882_ = _e631;
    if !(_e631) {
        let _e633 = n_15;
        let _e634 = l_4;
        phi_5882_ = (dot(_e633, _e634) > 0f);
    }
    let _e638 = phi_5882_;
    let _e639 = translucent;
    let _e640 = (_e638 || _e639);
    phi_5890_ = _e640;
    if !(_e640) {
        let _e642 = debugView_u0028_();
        phi_5890_ = (_e642 == 9i);
    }
    let _e645 = phi_5890_;
    if _e645 {
        let _e646 = surfaceNormal;
        param_178 = _e646;
        let _e647 = n_15;
        param_179 = _e647;
        let _e648 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_178), (&param_179));
        let _e649 = translucent;
        phi_5905_ = _e649;
        if _e649 {
            let _e650 = n_15;
            let _e651 = l_4;
            phi_5905_ = (dot(_e650, _e651) < 0f);
        }
        let _e655 = phi_5905_;
        if _e655 {
            let _e658 = unnamed_1.drawThin[3u];
            local_20 = _e658;
        } else {
            local_20 = 0f;
        }
        param_180 = _e648;
        let _e659 = dpdx_3;
        param_181 = _e659;
        let _e660 = dpdy_3;
        param_182 = _e660;
        let _e661 = depthSlope_1;
        param_183 = _e661;
        let _e662 = local_20;
        param_184 = _e662;
        let _e663 = sunVisibility_u0028_vf3_u003b_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_180), (&param_181), (&param_182), (&param_183), (&param_184));
        shadow_1 = _e663;
        let _e664 = shadow_1;
        if (_e664 > 0f) {
            let _e666 = shadedBase;
            param_185 = _e666;
            let _e667 = metallic_4;
            param_186 = _e667;
            let _e668 = roughness_6;
            param_187 = _e668;
            param_188 = 1f;
            let _e669 = n_15;
            param_189 = _e669;
            let _e670 = v_9;
            param_190 = _e670;
            let _e671 = l_4;
            param_191 = _e671;
            let _e672 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_185), (&param_186), (&param_187), (&param_188), (&param_189), (&param_190), (&param_191));
            direct_1 = _e672;
            let _e673 = translucent;
            if _e673 {
                let _e674 = farBase;
                let _e675 = n_15;
                let _e676 = l_4;
                let _e682 = direct_1;
                direct_1 = (_e682 + (_e674 * (0.96f * max(-(dot(_e675, _e676)), 0f))));
            }
            let _e686 = unnamed.skyLight[0i];
            let _e688 = shadow_1;
            let _e690 = direct_1;
            direct_1 = (_e690 * (_e686.xyz * _e688));
        }
    }
    first_2 = 0i;
    count_4 = 0i;
    let _e695 = unnamed.localLights[0i][0u];
    clustered = (_e695 > 0.5f);
    if NO_LOCAL_LIGHTS {
        clustered = false;
    }
    let _e697 = clustered;
    if _e697 {
        let _e700 = unnamed.localLights[1i];
        grid_3 = _e700;
        let _e703 = unnamed.localLights[2i];
        slices = _e703;
        let _e704 = screenPosition;
        let _e707 = screenPosition[2u];
        ndc_5 = (_e704.xy / vec2(_e707));
        let _e710 = ndc_5;
        let _e714 = grid_3;
        let _e718 = grid_3;
        tile_4 = vec2<i32>(clamp(floor((((_e710 * 0.5f) + vec2(0.5f)) * _e714.xy)), vec2<f32>(0f, 0f), (_e718.xy - vec2(1f))));
        let _e724 = world;
        let _e726 = unnamed_1.camera;
        range_1 = length((_e724 - _e726.xyz));
        let _e730 = range_1;
        let _e732 = slices[0u];
        if (_e730 <= _e732) {
            local_21 = 0i;
        } else {
            let _e734 = range_1;
            let _e736 = slices[0u];
            let _e740 = slices[1u];
            local_21 = i32(floor((log((_e734 / _e736)) * _e740)));
        }
        let _e744 = local_21;
        slice = _e744;
        let _e745 = slice;
        let _e747 = grid_3[2u];
        if (_e745 < i32(_e747)) {
            let _e750 = slice;
            let _e752 = grid_3[1u];
            let _e756 = tile_4[1u];
            let _e759 = grid_3[0u];
            let _e763 = tile_4[0u];
            cluster = ((((_e750 * i32(_e752)) + _e756) * i32(_e759)) + _e763);
            let _e766 = grid_3[3u];
            let _e768 = cluster;
            param_192 = (i32(_e766) + (_e768 / 2i));
            let _e771 = lightTexel_u0028_i1_u003b((&param_192));
            ranges = _e771;
            let _e772 = cluster;
            if ((_e772 & 1i) == 0i) {
                let _e775 = ranges;
                local_22 = _e775.xy;
            } else {
                let _e777 = ranges;
                local_22 = _e777.zw;
            }
            let _e779 = local_22;
            entry = _e779;
            let _e781 = entry[0u];
            first_2 = i32(_e781);
            let _e784 = entry[1u];
            count_4 = i32(_e784);
        }
    }
    k_2 = 0i;
    loop {
        let _e786 = k_2;
        let _e787 = count_4;
        if (_e786 < _e787) {
            let _e789 = first_2;
            let _e790 = k_2;
            item = (_e789 + _e790);
            let _e795 = unnamed.localLights[2i][2u];
            let _e797 = item;
            param_193 = (i32(_e795) + (_e797 / 4i));
            let _e800 = lightTexel_u0028_i1_u003b((&param_193));
            let _e801 = item;
            let _e802 = (_e801 & 3i);
            i_7 = i32(select(select(select(_e800[0i], _e800[1i], (1i == _e802)), _e800[2i], (2i == _e802)), _e800[3i], (3i == _e802)));
            let _e818 = i_7;
            offset_12 = (4i * _e818);
            let _e820 = offset_12;
            param_194 = _e820;
            let _e821 = lightTexel_u0028_i1_u003b((&param_194));
            source = _e821;
            let _e822 = offset_12;
            param_195 = (_e822 + 1i);
            let _e824 = lightTexel_u0028_i1_u003b((&param_195));
            intensity_1 = _e824;
            let _e825 = intensity_1;
            if !(any((_e825.xyz > vec3<f32>(0f, 0f, 0f)))) {
                continue;
            }
            let _e830 = source;
            let _e832 = world;
            delta = (_e830.xyz - _e832);
            let _e834 = delta;
            let _e835 = delta;
            d2_ = dot(_e834, _e835);
            let _e838 = source[3u];
            let _e840 = source[3u];
            r2_ = (_e838 * _e840);
            let _e842 = d2_;
            let _e844 = d2_;
            let _e845 = r2_;
            if ((_e842 <= 0.00000000000000000001f) || (_e844 >= _e845)) {
                continue;
            }
            let _e848 = delta;
            let _e849 = d2_;
            toward = (_e848 * inverseSqrt(_e849));
            let _e852 = n_15;
            let _e853 = toward;
            let _e856 = translucent;
            if ((dot(_e852, _e853) <= 0f) && !(_e856)) {
                continue;
            }
            let _e859 = d2_;
            let _e860 = r2_;
            ratio = (_e859 / _e860);
            let _e862 = ratio;
            let _e863 = ratio;
            cutoff = max(0f, (1f - (_e862 * _e863)));
            let _e867 = cutoff;
            let _e868 = cutoff;
            let _e870 = d2_;
            attenuation = ((_e867 * _e868) / max(_e870, 0.0001f));
            let _e874 = intensity_1[3u];
            spot_1 = (_e874 > 0.5f);
            let _e876 = offset_12;
            param_196 = (_e876 + 2i);
            let _e878 = lightTexel_u0028_i1_u003b((&param_196));
            cone = _e878;
            let _e879 = offset_12;
            param_197 = (_e879 + 3i);
            let _e881 = lightTexel_u0028_i1_u003b((&param_197));
            settings_1 = _e881;
            let _e882 = spot_1;
            if _e882 {
                let _e883 = cone;
                let _e885 = toward;
                angle = dot(_e883.xyz, -(_e885));
                let _e888 = angle;
                let _e890 = cone[3u];
                if (_e888 <= _e890) {
                    continue;
                }
                let _e893 = settings_1[0u];
                let _e895 = cone[3u];
                if (_e893 > _e895) {
                    let _e898 = cone[3u];
                    let _e900 = settings_1[0u];
                    let _e901 = angle;
                    let _e903 = attenuation;
                    attenuation = (_e903 * smoothstep(_e898, _e900, _e901));
                }
            }
            let _e906 = settings_1[1u];
            if (_e906 > 0.5f) {
                let _e908 = d2_;
                let _e911 = settings_1[1u];
                param_198 = _e911;
                let _e912 = spot_1;
                param_199 = _e912;
                let _e913 = source;
                param_200 = _e913.xyz;
                let _e915 = toward;
                param_201 = _e915;
                param_202 = sqrt(_e908);
                let _e917 = cone[3u];
                param_203 = _e917;
                let _e918 = localVisibility_u0028_f1_u003b_b1_u003b_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b((&param_198), (&param_199), (&param_200), (&param_201), (&param_202), (&param_203));
                let _e919 = attenuation;
                attenuation = (_e919 * _e918);
            }
            let _e921 = shadedBase;
            param_204 = _e921;
            let _e922 = metallic_4;
            param_205 = _e922;
            let _e923 = roughness_6;
            param_206 = _e923;
            let _e925 = settings_1[3u];
            param_207 = _e925;
            let _e926 = n_15;
            param_208 = _e926;
            let _e927 = v_9;
            param_209 = _e927;
            let _e928 = toward;
            param_210 = _e928;
            let _e929 = directBrdf_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_204), (&param_205), (&param_206), (&param_207), (&param_208), (&param_209), (&param_210));
            reflected = _e929;
            let _e930 = translucent;
            if _e930 {
                let _e931 = farBase;
                let _e932 = n_15;
                let _e933 = toward;
                let _e939 = reflected;
                reflected = (_e939 + (_e931 * (0.96f * max(-(dot(_e932, _e933)), 0f))));
            }
            let _e941 = reflected;
            let _e942 = intensity_1;
            let _e945 = attenuation;
            let _e948 = direct_1;
            direct_1 = (_e948 + ((_e941 * _e942.xyz) * (_e945 / 3.1415927f)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e950 = k_2;
            k_2 = (_e950 + 1i);
        }
    }
    let _e952 = shadedBase;
    param_211 = _e952;
    let _e953 = metallic_4;
    param_212 = _e953;
    let _e954 = roughness_6;
    param_213 = _e954;
    let _e955 = ao_3;
    param_214 = _e955;
    let _e956 = n_15;
    param_215 = _e956;
    let _e957 = v_9;
    param_216 = _e957;
    let _e958 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_211), (&param_212), (&param_213), (&param_214), (&param_215), (&param_216), (&param_217));
    let _e959 = param_217;
    reflection_2 = _e959;
    ambient_1 = _e958;
    let _e960 = translucent;
    if _e960 {
        let _e961 = n_15;
        let _e963 = farBase;
        param_218 = _e963;
        param_219 = 0f;
        param_220 = 1f;
        let _e964 = ao_3;
        param_221 = _e964;
        param_222 = -(_e961);
        let _e965 = v_9;
        param_223 = _e965;
        let _e966 = indirectLight_u0028_vf3_u003b_f1_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b((&param_218), (&param_219), (&param_220), (&param_221), (&param_222), (&param_223), (&param_224));
        let _e967 = param_224;
        mirrored = _e967;
        behind_1 = _e966;
        let _e968 = behind_1;
        let _e969 = mirrored;
        let _e971 = ambient_1;
        ambient_1 = (_e971 + (_e968 - _e969));
    }
    let _e973 = shadedBase;
    param_225 = _e973;
    let _e974 = metallic_4;
    param_226 = _e974;
    let _e975 = ao_3;
    param_227 = _e975;
    let _e976 = n_15;
    param_228 = _e976;
    let _e977 = lightningLight_u0028_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b((&param_225), (&param_226), (&param_227), (&param_228));
    flash_1 = _e977;
    let _e978 = debugView_u0028_();
    view_1 = _e978;
    let _e979 = view_1;
    if (_e979 != 0i) {
        let _e981 = direct_1;
        let _e982 = flash_1;
        let _e986 = unnamed_1.sun[3u];
        let _e988 = ambient_1;
        let _e989 = reflection_2;
        let _e993 = unnamed_1.sun[3u];
        let _e995 = reflection_2;
        let _e998 = unnamed_1.sun[3u];
        let _e1000 = view_1;
        param_229 = _e1000;
        let _e1001 = base_5;
        param_230 = _e1001.xyz;
        let _e1003 = n_15;
        param_231 = _e1003;
        let _e1004 = roughness_6;
        param_232 = _e1004;
        param_233 = ((_e981 + _e982) * _e986);
        param_234 = ((_e988 - _e989) * _e993);
        param_235 = (_e995 * _e998);
        let _e1005 = shadow_1;
        param_236 = _e1005;
        let _e1006 = debugPixel_u0028_i1_u003b_vf3_u003b_vf3_u003b_f1_u003b_vf3_u003b_vf3_u003b_vf3_u003b_f1_u003b((&param_229), (&param_230), (&param_231), (&param_232), (&param_233), (&param_234), (&param_235), (&param_236));
        return _e1006;
    }
    let _e1007 = flash_1;
    let _e1008 = ambient_1;
    ambient_1 = (_e1008 + _e1007);
    let _e1010 = direct_1;
    let _e1011 = ambient_1;
    let _e1013 = emission;
    param_237 = ((_e1010 + _e1011) + _e1013);
    let _e1015 = applyHaze_u0028_vf3_u003b((&param_237));
    let _e1018 = unnamed_1.sun[3u];
    radiance = (_e1015 * _e1018);
    let _e1021 = surfaceMode[1u];
    if (_e1021 > 0.5f) {
        let _e1023 = radiance;
        let _e1026 = clamp(_e1023, vec3(0f), vec3(65504f));
        let _e1028 = base_5[3u];
        return vec4<f32>(_e1026.x, _e1026.y, _e1026.z, _e1028);
    }
    let _e1033 = radiance;
    param_238 = _e1033;
    let _e1034 = linearToSrgb_u0028_vf3_u003b((&param_238));
    let _e1036 = base_5[3u];
    return vec4<f32>(_e1034.x, _e1034.y, _e1034.z, _e1036);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at_5: ptr<function, vec2<f32>>, cell_3: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e297 = (*lod);
    let _e302 = unnamed_1.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e297)))) / _e302.xy);
    let _e306 = (*cell_3);
    let _e307 = (*at_5);
    let _e308 = inset;
    let _e309 = inset;
    let _e315 = unnamed_1.impostorShape;
    return ((_e306 + clamp(_e307, _e308, (vec2(1f) - _e309))) / _e315.yz);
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
    var phi_6706_: bool;

    let _e323 = (*view_2)[3u];
    if (_e323 <= 0f) {
        return;
    }
    let _e325 = (*view_2);
    d_9 = _e325.xyz;
    let _e328 = d_9[2u];
    let _e330 = d_9[0u];
    right = normalize(vec3<f32>(_e328, 0f, -(_e330)));
    let _e334 = d_9;
    let _e335 = right;
    up_1 = cross(_e334, _e335);
    let _e337 = d_9;
    level_1 = length(_e337.xz);
    let _e342 = unnamed_1.impostorCenter[3u];
    wide = _e342;
    let _e345 = unnamed_1.impostorShape[0u];
    tall = _e345;
    let _e346 = wide;
    let _e347 = tall;
    let _e348 = level_1;
    let _e350 = wide;
    let _e352 = d_9[1u];
    size_5 = vec2<f32>(_e346, ((_e347 * _e348) + (_e350 * _e352)));
    let _e356 = wide;
    let _e357 = level_1;
    let _e359 = tall;
    let _e361 = d_9[1u];
    deep = ((_e356 * _e357) + (_e359 * _e361));
    let _e364 = (*toward_1);
    let _e365 = d_9;
    lean = max(dot(_e364, _e365), 0.3f);
    let _e368 = cardPoint_1;
    let _e369 = right;
    let _e371 = cardPoint_1;
    let _e372 = up_1;
    at_6 = vec2<f32>(dot(_e368, _e369), dot(_e371, _e372));
    let _e375 = (*toward_1);
    let _e376 = right;
    let _e378 = (*toward_1);
    let _e379 = up_1;
    along_1 = vec2<f32>(dot(_e375, _e376), dot(_e378, _e379));
    let _e382 = at_6;
    let _e384 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e382) / _e384));
    let _e387 = uv_7;
    param_239 = _e387;
    let _e388 = (*cell_4);
    param_240 = _e388;
    let _e389 = (*lod_1);
    param_241 = _e389;
    let _e390 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_239), (&param_240), (&param_241));
    let _e391 = (*lod_1);
    let _e392 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e390, _e391);
    depth_2 = ((_e392.z * 2f) - 1f);
    let _e396 = depth_2;
    let _e397 = deep;
    let _e399 = cardPoint_1;
    let _e400 = d_9;
    let _e403 = lean;
    reach_2 = (((_e396 * _e397) - dot(_e399, _e400)) / _e403);
    let _e405 = at_6;
    let _e406 = along_1;
    let _e407 = reach_2;
    let _e411 = size_5;
    uv_7 = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e405 + (_e406 * _e407))) / _e411));
    let _e414 = uv_7;
    let _e416 = any((_e414 < vec2<f32>(0f, 0f)));
    phi_6706_ = _e416;
    if !(_e416) {
        let _e418 = uv_7;
        phi_6706_ = any((_e418 > vec2<f32>(1f, 1f)));
    }
    let _e422 = phi_6706_;
    if _e422 {
        return;
    }
    let _e423 = uv_7;
    param_242 = _e423;
    let _e424 = (*cell_4);
    param_243 = _e424;
    let _e425 = (*lod_1);
    param_244 = _e425;
    let _e426 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_242), (&param_243), (&param_244));
    uv_7 = _e426;
    let _e427 = uv_7;
    let _e428 = (*lod_1);
    let _e429 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e427, _e428);
    base_6 = _e429;
    let _e431 = (*view_2)[3u];
    let _e433 = base_6[3u];
    weight_1 = (_e431 * _e433);
    let _e435 = weight_1;
    if (_e435 <= 0f) {
        return;
    }
    let _e437 = weight_1;
    let _e439 = (*sum).alpha;
    (*sum).alpha = (_e439 + _e437);
    let _e442 = uv_7;
    let _e443 = (*lod_1);
    let _e444 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e442, _e443);
    shape_1 = _e444;
    let _e445 = shape_1;
    tilt = ((_e445.xy * 2f) - vec2(1f));
    let _e450 = weight_1;
    let _e451 = base_6;
    let _e455 = (*sum).color;
    (*sum).color = (_e455 + (_e451.xyz * _e450));
    let _e458 = weight_1;
    let _e459 = right;
    let _e461 = tilt[0u];
    let _e463 = up_1;
    let _e465 = tilt[1u];
    let _e468 = d_9;
    let _e469 = tilt;
    let _e470 = tilt;
    let _e479 = (*sum).normal;
    (*sum).normal = (_e479 + ((((_e459 * _e461) + (_e463 * _e465)) + (_e468 * sqrt(max(0f, (1f - dot(_e469, _e470)))))) * _e458));
    let _e482 = weight_1;
    let _e483 = uv_7;
    let _e484 = (*lod_1);
    let _e487 = textureSampleLevel(impostorMaterialTexture, impostorMaterialSampler, _e483, max((_e484 - 1f), 0f));
    let _e488 = _e487.xyz;
    let _e490 = shape_1[3u];
    let _e497 = (*sum).material;
    (*sum).material = (_e497 + (vec4<f32>(_e488.x, _e488.y, _e488.z, _e490) * _e482));
    let _e500 = weight_1;
    let _e501 = reach_2;
    let _e504 = (*sum).reach;
    (*sum).reach = (_e504 + (_e500 * _e501));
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

    let _e320 = unnamed_1.impostorTile;
    let _e325 = unnamed_1.impostorCenter[3u];
    let _e328 = unnamed_1.impostorShape[0u];
    texels = ((_e320.xy * 0.5f) / vec2<f32>(_e325, _e328));
    let _e331 = cardPoint_1;
    let _e332 = dpdx(_e331);
    dx_1 = _e332;
    let _e333 = cardPoint_1;
    let _e334 = dpdy(_e333);
    dy_1 = _e334;
    let _e335 = dx_1;
    let _e336 = dx_1;
    let _e338 = dy_1;
    let _e339 = dy_1;
    let _e346 = texels[0u];
    let _e348 = texels[1u];
    let _e355 = unnamed_1.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e335, _e336), dot(_e338, _e339)), 0.000000000001f))) + log2(max(_e346, _e348))) - 0.5f), 0f, _e355);
    let _e357 = cardEye_1;
    let _e358 = cardPoint_1;
    toward_2 = normalize((_e357 - _e358));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e362 = viewColumns_1[0u];
    let _e364 = viewRows_1[0u];
    let _e366 = view0_1;
    param_245 = _e366;
    param_246 = vec2<f32>(_e362, _e364);
    let _e367 = toward_2;
    param_247 = _e367;
    let _e368 = lod_2;
    param_248 = _e368;
    let _e369 = sum_1;
    param_249 = _e369;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_245), (&param_246), (&param_247), (&param_248), (&param_249));
    let _e370 = param_249;
    sum_1 = _e370;
    let _e372 = sum_1.alpha;
    let _e374 = view1_1[3u];
    let _e377 = view2_1[3u];
    if (((_e372 + _e374) + _e377) >= 0.49f) {
        let _e381 = viewColumns_1[1u];
        let _e383 = viewRows_1[1u];
        let _e385 = view1_1;
        param_250 = _e385;
        param_251 = vec2<f32>(_e381, _e383);
        let _e386 = toward_2;
        param_252 = _e386;
        let _e387 = lod_2;
        param_253 = _e387;
        let _e388 = sum_1;
        param_254 = _e388;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_250), (&param_251), (&param_252), (&param_253), (&param_254));
        let _e389 = param_254;
        sum_1 = _e389;
    }
    let _e391 = sum_1.alpha;
    let _e393 = view2_1[3u];
    if ((_e391 + _e393) >= 0.49f) {
        let _e397 = viewColumns_1[2u];
        let _e399 = viewRows_1[2u];
        let _e401 = view2_1;
        param_255 = _e401;
        param_256 = vec2<f32>(_e397, _e399);
        let _e402 = toward_2;
        param_257 = _e402;
        let _e403 = lod_2;
        param_258 = _e403;
        let _e404 = sum_1;
        param_259 = _e404;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_255), (&param_256), (&param_257), (&param_258), (&param_259));
        let _e405 = param_259;
        sum_1 = _e405;
    }
    let _e407 = sum_1.alpha;
    share_1 = (1f / max(_e407, 0.001f));
    let _e411 = sum_1.color;
    let _e412 = share_1;
    (*color) = (_e411 * _e412);
    let _e415 = sum_1.normal;
    (*normal_1) = _e415;
    let _e417 = sum_1.material;
    let _e418 = share_1;
    (*material) = (_e417 * _e418);
    let _e420 = cardPoint_1;
    let _e421 = toward_2;
    let _e423 = sum_1.reach;
    let _e424 = share_1;
    (*point) = (_e420 + (_e421 * (_e423 * _e424)));
    let _e429 = sum_1.alpha;
    return _e429;
}

fn main_1() {
    var facing_1: vec3<f32>;
    var local_23: vec3<f32>;
    var param_260: vec3<f32>;
    var param_261: vec3<f32>;
    var param_262: vec4<f32>;
    var param_263: vec3<f32>;
    var turn: mat3x3<f32>;
    var lengths: vec3<f32>;
    var param_264: vec3<f32>;
    var param_265: vec3<f32>;

    snowCover = 0f;
    let _e303 = gl_FragCoord_1;
    let _e306 = unnamed_1.pixelToNdc;
    let _e310 = unnamed_1.pixelToNdc;
    let _e312 = ((_e303.xy * _e306.xy) + _e310.zw);
    let _e315 = unnamed_1.drawTransmission[3u];
    screenPosition = vec4<f32>(_e312.x, _e312.y, 1f, _e315);
    let _e320 = unnamed_1.drawMaterial;
    surfaceMode = _e320;
    let _e322 = unnamed_1.drawFactors;
    metalRoughOcclusion = _e322;
    let _e324 = unnamed_1.drawRegion;
    mapRegion = _e324;
    let _e325 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_260), (&param_261), (&param_262), (&param_263));
    let _e326 = param_260;
    albedo[0u] = _e326.x;
    albedo[1u] = _e326.y;
    albedo[2u] = _e326.z;
    let _e333 = param_261;
    facing_1 = _e333;
    let _e334 = param_262;
    bakedMaterial = _e334;
    let _e335 = param_263;
    local_23 = _e335;
    if (_e325 < 0.49f) {
        discard;
    }
    let _e337 = albedo;
    let _e339 = instanceTint_1;
    let _e340 = (_e337.xyz * _e339);
    albedo = vec4<f32>(_e340.x, _e340.y, _e340.z, 1f);
    let _e345 = turn0_1;
    let _e346 = _e345.xyz;
    let _e347 = turn1_1;
    let _e348 = _e347.xyz;
    let _e349 = turn2_1;
    let _e350 = _e349.xyz;
    turn = mat3x3<f32>(vec3<f32>(_e346.x, _e346.y, _e346.z), vec3<f32>(_e348.x, _e348.y, _e348.z), vec3<f32>(_e350.x, _e350.y, _e350.z));
    let _e365 = turn0_1[3u];
    let _e367 = turn1_1[3u];
    let _e369 = turn2_1[3u];
    let _e371 = turn;
    let _e373 = unnamed_1.impostorCenter;
    let _e375 = local_23;
    let _e379 = swayed_1;
    world = ((vec3<f32>(_e365, _e367, _e369) + (_e371 * (_e373.xyz + _e375))) + _e379);
    let _e382 = turn[0];
    let _e384 = turn[0];
    let _e387 = turn[1];
    let _e389 = turn[1];
    let _e392 = turn[2];
    let _e394 = turn[2];
    lengths = vec3<f32>(dot(_e382, _e384), dot(_e387, _e389), dot(_e392, _e394));
    let _e397 = turn;
    let _e398 = facing_1;
    let _e399 = lengths;
    param_264 = (_e397 * (_e398 / max(_e399, vec3<f32>(0.0000001f, 0.0000001f, 0.0000001f))));
    param_265 = vec3<f32>(0f, 1f, 0f);
    let _e403 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_264), (&param_265));
    surfaceNormal = _e403;
    let _e404 = physicalColor_u0028_();
    pixel = _e404;
    let _e405 = debugView_u0028_();
    if (_e405 == 0i) {
        let _e407 = softEdge_u0028_();
        let _e409 = pixel[3u];
        pixel[3u] = (_e409 * _e407);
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
    var local_24: vec3<f32>;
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

    let _e326 = unnamed.cascadeSettings[2u];
    reach_3 = _e326;
    let _e327 = reach_3;
    let _e329 = (NO_CONTACT_SHADOWS || (_e327 <= 0f));
    phi_1353_ = _e329;
    if !(_e329) {
        let _e331 = (*n_16);
        let _e332 = (*l_5);
        phi_1353_ = (dot(_e331, _e332) <= 0f);
    }
    let _e336 = phi_1353_;
    if _e336 {
        return 1f;
    }
    let _e337 = textureDimensions(sceneDepthTexture, 0i);
    size_6 = vec2<f32>(vec2<i32>(_e337));
    let _e341 = unnamed.cameraViewProjection;
    let _e342 = (*p_14);
    origin_2 = (_e341 * vec4<f32>(_e342.x, _e342.y, _e342.z, 1f));
    let _e349 = unnamed.cameraViewProjection;
    let _e350 = (*l_5);
    let _e351 = reach_3;
    let _e352 = (_e350 * _e351);
    delta_1 = (_e349 * vec4<f32>(_e352.x, _e352.y, _e352.z, 0f));
    let _e358 = origin_2;
    let _e359 = delta_1;
    end = (_e358 + _e359);
    let _e362 = origin_2[3u];
    let _e363 = (_e362 <= 0f);
    phi_1399_ = _e363;
    if !(_e363) {
        let _e366 = end[3u];
        phi_1399_ = (_e366 <= 0f);
    }
    let _e369 = phi_1399_;
    if _e369 {
        return 1f;
    }
    let _e370 = origin_2;
    let _e373 = origin_2[3u];
    screen = (_e370.xy / vec2(_e373));
    let _e376 = end;
    let _e379 = end[3u];
    let _e382 = screen;
    let _e384 = size_6;
    pixels = length((((_e376.xy / vec2(_e379)) - _e382) * (_e384 * 0.5f)));
    let _e388 = pixels;
    if (_e388 <= 1f) {
        return 1f;
    }
    let _e390 = pixels;
    weight_2 = smoothstep(1f, 4f, _e390);
    let _e392 = (*dpdx_4);
    let _e393 = (*dpdy_4);
    plane_12 = cross(_e392, _e393);
    let _e395 = plane_12;
    let _e396 = plane_12;
    area = dot(_e395, _e396);
    let _e398 = area;
    if (_e398 > 0.00000000000000000001f) {
        let _e400 = plane_12;
        let _e401 = area;
        local_24 = (_e400 * inverseSqrt(_e401));
    } else {
        let _e404 = (*n_16);
        local_24 = _e404;
    }
    let _e405 = local_24;
    plane_12 = _e405;
    let _e406 = plane_12;
    let _e407 = (*l_5);
    if (dot(_e406, _e407) < 0f) {
        let _e410 = plane_12;
        plane_12 = -(_e410);
    }
    let _e412 = reach_3;
    let _e414 = (*dpdx_4);
    let _e416 = (*dpdy_4);
    clearance = max((0.01f * _e412), (0.1f * min(length(_e414), length(_e416))));
    let _e421 = origin_2;
    let _e423 = unnamed.cameraViewProjection;
    let _e424 = plane_12;
    let _e425 = reach_3;
    let _e427 = (_e424 * (0.02f * _e425));
    start_1 = (_e421 + (_e423 * vec4<f32>(_e427.x, _e427.y, _e427.z, 0f)));
    k_3 = 1i;
    loop {
        let _e434 = k_3;
        if (_e434 <= 8i) {
            let _e436 = k_3;
            t_3 = (f32(_e436) / 8f);
            let _e439 = start_1;
            let _e440 = delta_1;
            let _e441 = t_3;
            clip_4 = (_e439 + (_e440 * _e441));
            let _e445 = clip_4[3u];
            if (_e445 <= 0f) {
                break;
            }
            let _e447 = clip_4;
            let _e450 = clip_4[3u];
            ndc_6 = (_e447.xyz / vec3(_e450));
            let _e453 = ndc_6;
            let _e457 = any((abs(_e453.xy) > vec2<f32>(1f, 1f)));
            phi_1531_ = _e457;
            if !(_e457) {
                let _e460 = ndc_6[2u];
                phi_1531_ = (_e460 < 0f);
            }
            let _e463 = phi_1531_;
            phi_1538_ = _e463;
            if !(_e463) {
                let _e466 = ndc_6[2u];
                phi_1538_ = (_e466 > 1f);
            }
            let _e469 = phi_1538_;
            if _e469 {
                break;
            }
            let _e470 = ndc_6;
            let _e475 = size_6;
            let _e477 = size_6;
            let _e484 = size_6;
            uv_8 = ((floor(clamp((((_e470.xy * 0.5f) + vec2(0.5f)) * _e475), vec2<f32>(0f, 0f), (_e477 - vec2(1f)))) + vec2(0.5f)) / _e484);
            let _e486 = uv_8;
            center_2 = ((_e486 * 2f) - vec2(1f));
            let _e491 = uv_8[1u];
            uv_8[1u] = (1f - _e491);
            let _e494 = uv_8;
            let _e495 = textureSampleLevel(sceneDepthTexture, sceneDepthSampler, _e494, 0f);
            d_10 = _e495.x;
            let _e497 = d_10;
            let _e499 = ndc_6[2u];
            if (_e497 >= _e499) {
                continue;
            }
            let _e501 = uv_8;
            let _e502 = size_6;
            let _e504 = gl_FragCoord_1;
            offset_13 = ((_e501 * _e502) - _e504.xy);
            let _e508 = gl_FragCoord_1[2u];
            let _e509 = (*depthSlope_2);
            let _e510 = offset_13;
            expected = (_e508 + dot(_e509, _e510));
            let _e513 = d_10;
            let _e514 = expected;
            let _e518 = offset_13[0u];
            let _e522 = offset_13[1u];
            if (abs((_e513 - _e514)) <= (0.0000004f * ((1f + abs(_e518)) + abs(_e522)))) {
                continue;
            }
            let _e528 = unnamed.cameraInverse;
            let _e529 = center_2;
            let _e530 = d_10;
            hit_2 = (_e528 * vec4<f32>(_e529.x, _e529.y, _e530, 1f));
            let _e536 = hit_2[3u];
            let _e537 = hit_2;
            let _e540 = (_e537.xyz / vec3(_e536));
            hit_2[0u] = _e540.x;
            hit_2[1u] = _e540.y;
            hit_2[2u] = _e540.z;
            let _e547 = hit_2;
            let _e549 = (*p_14);
            let _e551 = plane_12;
            let _e553 = clearance;
            if (dot((_e547.xyz - _e549), _e551) <= _e553) {
                continue;
            }
            let _e555 = (*p_14);
            let _e556 = plane_12;
            let _e558 = (*l_5);
            let _e559 = t_3;
            let _e562 = reach_3;
            q_15 = (_e555 + (((_e556 * 0.02f) + (_e558 * _e559)) * _e562));
            let _e566 = unnamed_1.camera;
            let _e568 = q_15;
            let _e571 = unnamed_1.camera;
            let _e573 = hit_2;
            gap_2 = (distance(_e566.xyz, _e568) - distance(_e571.xyz, _e573.xyz));
            let _e577 = gap_2;
            let _e578 = reach_3;
            let _e581 = gap_2;
            let _e582 = reach_3;
            if ((_e577 > (0.01f * _e578)) && (_e581 < _e582)) {
                let _e585 = k_3;
                let _e589 = weight_2;
                return mix(1f, (f32((_e585 - 1i)) / 8f), _e589);
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e591 = k_3;
            k_3 = (_e591 + 1i);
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
