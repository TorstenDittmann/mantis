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
}

struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 32>,
}

@group(3) @binding(0)
var<uniform> unnamed: LocalLighting;
@group(3) @binding(1)
var<uniform> unnamed_1: Fog;
@group(2) @binding(2)
var shadowMapTexture: texture_2d<f32>;
@group(2) @binding(3)
var shadowMapSampler: sampler;
@group(2) @binding(4)
var localLightDataTexture: texture_2d<f32>;
@group(2) @binding(5)
var localLightDataSampler: sampler;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;

fn linearToSrgb_u0028_vf3_u003b(c: ptr<function, vec3<f32>>) -> vec3<f32> {
    let _e113 = (*c);
    (*c) = clamp(_e113, vec3(0f), vec3(1f));
    let _e117 = (*c);
    let _e122 = (*c);
    let _e124 = (*c);
    return select(((pow(_e117, vec3<f32>(0.41666666f, 0.41666666f, 0.41666666f)) * 1.055f) - vec3(0.055f)), (_e122 * 12.92f), (_e124 <= vec3<f32>(0.0031308f, 0.0031308f, 0.0031308f)));
}

fn hash21_u0028_vf2_u003b(p: ptr<function, vec2<f32>>) -> f32 {
    var a: vec3<f32>;

    let _e114 = (*p);
    a = fract((_e114.xyx * vec3<f32>(0.1031f, 0.103f, 0.0973f)));
    let _e118 = a;
    let _e119 = a;
    let _e124 = a;
    a = (_e124 + vec3(dot(_e118, (_e119.yzx + vec3(33.33f)))));
    let _e128 = a[0u];
    let _e130 = a[1u];
    let _e133 = a[2u];
    return fract(((_e128 + _e130) * _e133));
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
    var inside: f32;
    var edge: f32;

    let _e126 = unnamed.weatherData[1i][3u];
    count = i32(_e126);
    let _e130 = unnamed.weatherData[2i];
    let _e135 = unnamed.weatherData[3i][3u];
    slant = (_e130.xy / vec2(max(_e135, 0.001f)));
    cover = 0f;
    i = 0i;
    loop {
        let _e139 = i;
        if (_e139 < 8i) {
            let _e141 = i;
            let _e142 = count;
            if (_e141 >= _e142) {
                break;
            }
            let _e144 = i;
            let _e149 = unnamed.weatherData[(4i + (2i * _e144))];
            lo = _e149.xyz;
            let _e151 = i;
            let _e156 = unnamed.weatherData[(5i + (2i * _e151))];
            hi = _e156.xyz;
            let _e159 = lo[1u];
            let _e161 = (*p_1)[1u];
            h = (_e159 - _e161);
            let _e163 = h;
            if (_e163 < 0f) {
                continue;
            }
            let _e165 = (*p_1);
            let _e167 = slant;
            let _e168 = h;
            q = (_e165.xz - (_e167 * _e168));
            let _e172 = q[0u];
            let _e174 = lo[0u];
            let _e177 = hi[0u];
            let _e179 = q[0u];
            let _e183 = q[1u];
            let _e185 = lo[2u];
            let _e188 = hi[2u];
            let _e190 = q[1u];
            inside = min(min((_e172 - _e174), (_e177 - _e179)), min((_e183 - _e185), (_e188 - _e190)));
            let _e194 = h;
            edge = (0.08f + (0.03f * _e194));
            let _e197 = cover;
            let _e198 = edge;
            let _e200 = edge;
            let _e201 = inside;
            cover = max(_e197, smoothstep(-(_e198), _e200, _e201));
            continue;
        } else {
            break;
        }
        continuing {
            let _e204 = i;
            i = (_e204 + 1i);
        }
    }
    let _e206 = cover;
    return _e206;
}

fn precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b(eye: ptr<function, vec3<f32>>, ray: ptr<function, vec3<f32>>, dist: ptr<function, f32>, time: ptr<function, f32>, sky: ptr<function, vec3<f32>>, sunlit: ptr<function, vec3<f32>>) -> vec4<f32> {
    var rain: f32;
    var snow: f32;
    var flat2_: f32;
    var flatLength: f32;
    var angle: f32;
    var tangent: vec2<f32>;
    var sum: vec3<f32>;
    var covered: f32;
    var layer: i32;
    var radius: f32;
    var t: f32;
    var p_2: vec3<f32>;
    var param: vec3<f32>;
    var u: f32;
    var seed: f32;
    var fall: f32;
    var x: f32;
    var y: f32;
    var cell: vec2<f32>;
    var h_1: f32;
    var param_1: vec2<f32>;
    var cx: f32;
    var param_2: vec2<f32>;
    var cy: f32;
    var param_3: vec2<f32>;
    var across: f32;
    var along: f32;
    var a_1: f32;
    var fall_1: f32;
    var x_1: f32;
    var y_1: f32;
    var cell_1: vec2<f32>;
    var param_4: vec2<f32>;
    var center: vec2<f32>;
    var param_5: vec2<f32>;
    var param_6: vec2<f32>;
    var param_7: vec2<f32>;
    var r: f32;
    var a_2: f32;

    let _e160 = unnamed.weatherData[0i][3u];
    rain = _e160;
    let _e164 = unnamed.weatherData[2i][2u];
    snow = _e164;
    let _e165 = (*ray);
    let _e167 = (*ray);
    flat2_ = dot(_e165.xz, _e167.xz);
    let _e170 = rain;
    let _e171 = snow;
    let _e174 = flat2_;
    if (((_e170 + _e171) <= 0f) || (_e174 < 0.0001f)) {
        return vec4<f32>(0f, 0f, 0f, 0f);
    }
    let _e177 = flat2_;
    flatLength = sqrt(_e177);
    let _e180 = (*ray)[2u];
    let _e182 = (*ray)[0u];
    angle = atan2(_e180, _e182);
    let _e185 = (*ray)[2u];
    let _e188 = (*ray)[0u];
    let _e190 = flatLength;
    tangent = (vec2<f32>(-(_e185), _e188) / vec2(_e190));
    sum = vec3<f32>(0f, 0f, 0f);
    covered = 0f;
    layer = 0i;
    loop {
        let _e193 = layer;
        if (_e193 < 4i) {
            let _e195 = layer;
            radius = (1.5f * exp2(f32(_e195)));
            let _e199 = radius;
            let _e200 = flatLength;
            t = (_e199 / _e200);
            let _e202 = t;
            let _e203 = (*dist);
            if (_e202 >= _e203) {
                break;
            }
            let _e205 = (*eye);
            let _e206 = (*ray);
            let _e207 = t;
            p_2 = (_e205 + (_e206 * _e207));
            let _e210 = p_2;
            param = _e210;
            let _e211 = shelterCover_u0028_vf3_u003b((&param));
            if (_e211 > 0.5f) {
                continue;
            }
            let _e213 = angle;
            let _e214 = radius;
            u = (_e213 * _e214);
            let _e216 = layer;
            seed = (f32(_e216) * 13.7f);
            let _e219 = rain;
            if (_e219 > 0f) {
                fall = 9f;
                let _e221 = u;
                let _e223 = p_2[1u];
                let _e226 = unnamed.weatherData[2i];
                let _e228 = tangent;
                let _e231 = fall;
                x = (_e221 + ((_e223 * dot(_e226.xy, _e228)) / _e231));
                let _e235 = p_2[1u];
                let _e236 = fall;
                let _e237 = (*time);
                y = (_e235 + (_e236 * _e237));
                let _e240 = x;
                let _e242 = y;
                let _e246 = seed;
                cell = (floor(vec2<f32>((_e240 / 0.25f), (_e242 / 2.5f))) + vec2(_e246));
                let _e249 = cell;
                param_1 = _e249;
                let _e250 = hash21_u0028_vf2_u003b((&param_1));
                h_1 = _e250;
                let _e251 = h_1;
                let _e252 = rain;
                if (_e251 < _e252) {
                    let _e254 = x;
                    let _e258 = cell;
                    param_2 = (_e258 + vec2(3.1f));
                    let _e261 = hash21_u0028_vf2_u003b((&param_2));
                    cx = (((floor((_e254 / 0.25f)) + 0.2f) + (0.6f * _e261)) * 0.25f);
                    let _e265 = y;
                    let _e268 = cell;
                    param_3 = (_e268 + vec2(7.7f));
                    let _e271 = hash21_u0028_vf2_u003b((&param_3));
                    cy = ((floor((_e265 / 2.5f)) + (_e271 * 0.5f)) * 2.5f);
                    let _e275 = x;
                    let _e276 = cx;
                    let _e279 = radius;
                    across = (abs((_e275 - _e276)) / (0.004f + (0.002f * _e279)));
                    let _e283 = y;
                    let _e284 = cy;
                    along = ((_e283 - _e284) / 0.55f);
                    let _e287 = across;
                    let _e290 = along;
                    let _e293 = along;
                    a_1 = ((((1f - smoothstep(0.4f, 1f, _e287)) * step(0f, _e290)) * step(_e293, 1f)) * 0.4f);
                    let _e297 = a_1;
                    let _e298 = covered;
                    let _e301 = (*sky);
                    let _e303 = (*sunlit);
                    let _e307 = sum;
                    sum = (_e307 + (((_e301 * 0.8f) + (_e303 * 0.5f)) * (_e297 * (1f - _e298))));
                    let _e309 = a_1;
                    let _e310 = covered;
                    let _e313 = covered;
                    covered = (_e313 + (_e309 * (1f - _e310)));
                }
            }
            let _e315 = snow;
            if (_e315 > 0f) {
                fall_1 = 1.4f;
                let _e317 = u;
                let _e319 = p_2[1u];
                let _e322 = unnamed.weatherData[2i];
                let _e324 = tangent;
                let _e327 = fall_1;
                x_1 = (_e317 + ((_e319 * dot(_e322.xy, _e324)) / _e327));
                let _e331 = p_2[1u];
                let _e332 = fall_1;
                let _e333 = (*time);
                y_1 = (_e331 + (_e332 * _e333));
                let _e336 = x_1;
                let _e337 = y_1;
                let _e342 = seed;
                cell_1 = ((floor((vec2<f32>(_e336, _e337) / vec2(0.35f))) + vec2(_e342)) + vec2(41f));
                let _e347 = cell_1;
                param_4 = _e347;
                let _e348 = hash21_u0028_vf2_u003b((&param_4));
                let _e349 = snow;
                if (_e348 < _e349) {
                    let _e351 = x_1;
                    let _e352 = y_1;
                    let _e359 = cell_1;
                    param_5 = (_e359 + vec2(1.3f));
                    let _e362 = hash21_u0028_vf2_u003b((&param_5));
                    let _e363 = cell_1;
                    param_6 = (_e363 + vec2(9.1f));
                    let _e366 = hash21_u0028_vf2_u003b((&param_6));
                    center = (((floor((vec2<f32>(_e351, _e352) / vec2(0.35f))) + vec2(0.2f)) + (vec2<f32>(_e362, _e366) * 0.6f)) * 0.35f);
                    let _e371 = (*time);
                    let _e373 = cell_1;
                    param_7 = (_e373 + vec2(4.4f));
                    let _e376 = hash21_u0028_vf2_u003b((&param_7));
                    let _e382 = center[0u];
                    center[0u] = (_e382 + (0.06f * sin(((_e371 * 1.7f) + (6.28f * _e376)))));
                    let _e385 = x_1;
                    let _e386 = y_1;
                    let _e388 = center;
                    let _e391 = radius;
                    r = (length((vec2<f32>(_e385, _e386) - _e388)) / (0.012f + (0.004f * _e391)));
                    let _e395 = r;
                    a_2 = ((1f - smoothstep(0.5f, 1f, _e395)) * 0.85f);
                    let _e399 = a_2;
                    let _e400 = covered;
                    let _e404 = (*sky);
                    let _e405 = (*sunlit);
                    let _e408 = sum;
                    sum = (_e408 + ((_e404 + _e405) * ((_e399 * (1f - _e400)) * 0.9f)));
                    let _e410 = a_2;
                    let _e411 = covered;
                    let _e414 = covered;
                    covered = (_e414 + (_e410 * (1f - _e411)));
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e416 = layer;
            layer = (_e416 + 1i);
        }
    }
    let _e418 = sum;
    let _e419 = covered;
    return vec4<f32>(_e418.x, _e418.y, _e418.z, _e419);
}

fn cloudProfile_u0028_f1_u003b(h_2: ptr<function, f32>) -> f32 {
    let _e113 = (*h_2);
    let _e115 = (*h_2);
    return (smoothstep(0f, 0.25f, _e113) * smoothstep(1f, 0.55f, _e115));
}

fn noise2_u0028_vf2_u003b(p_3: ptr<function, vec2<f32>>) -> f32 {
    var q_1: vec2<f32>;
    var f: vec2<f32>;
    var param_8: vec2<f32>;
    var param_9: vec2<f32>;
    var param_10: vec2<f32>;
    var param_11: vec2<f32>;

    let _e119 = (*p_3);
    q_1 = floor(_e119);
    let _e121 = (*p_3);
    f = fract(_e121);
    let _e123 = f;
    let _e124 = f;
    let _e126 = f;
    f = ((_e123 * _e124) * (vec2(3f) - (_e126 * 2f)));
    let _e131 = q_1;
    param_8 = _e131;
    let _e132 = hash21_u0028_vf2_u003b((&param_8));
    let _e133 = q_1;
    param_9 = (_e133 + vec2<f32>(1f, 0f));
    let _e135 = hash21_u0028_vf2_u003b((&param_9));
    let _e137 = f[0u];
    let _e139 = q_1;
    param_10 = (_e139 + vec2<f32>(0f, 1f));
    let _e141 = hash21_u0028_vf2_u003b((&param_10));
    let _e142 = q_1;
    param_11 = (_e142 + vec2<f32>(1f, 1f));
    let _e144 = hash21_u0028_vf2_u003b((&param_11));
    let _e146 = f[0u];
    let _e149 = f[1u];
    return mix(mix(_e132, _e135, _e137), mix(_e141, _e144, _e146), _e149);
}

fn cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b(xz: ptr<function, vec2<f32>>, time_1: ptr<function, f32>, layer_1: ptr<function, vec4<f32>>, motion: ptr<function, vec4<f32>>) -> f32 {
    var p_4: vec2<f32>;
    var n: f32;
    var param_12: vec2<f32>;
    var param_13: vec2<f32>;
    var param_14: vec2<f32>;

    let _e121 = (*xz);
    let _e122 = (*motion);
    let _e124 = (*time_1);
    let _e128 = (*motion)[2u];
    p_4 = ((_e121 - (_e122.xy * _e124)) / vec2(_e128));
    let _e131 = p_4;
    param_12 = _e131;
    let _e132 = noise2_u0028_vf2_u003b((&param_12));
    let _e134 = p_4;
    param_13 = ((_e134 * 2.03f) + vec2(7.1f));
    let _e138 = noise2_u0028_vf2_u003b((&param_13));
    let _e141 = p_4;
    param_14 = ((_e141 * 4.11f) + vec2(2.3f));
    let _e145 = noise2_u0028_vf2_u003b((&param_14));
    n = (((0.5f * _e132) + (0.3f * _e138)) + (0.2f * _e145));
    let _e149 = (*layer_1)[2u];
    let _e153 = (*layer_1)[2u];
    let _e156 = n;
    return smoothstep(((1f - _e149) - 0.12f), ((1f - _e153) + 0.12f), _e156);
}

fn phase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c_1: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e115 = (*g);
    let _e116 = (*g);
    let _e119 = (*g);
    let _e121 = (*c_1);
    d = ((1f + (_e115 * _e116)) - ((2f * _e119) * _e121));
    let _e124 = (*g);
    let _e125 = (*g);
    let _e128 = d;
    let _e130 = d;
    return ((1f - (_e124 * _e125)) / ((12.566371f * _e128) * sqrt(_e130)));
}

fn lightTexel_u0028_i1_u003b(index: ptr<function, i32>) -> vec4<f32> {
    let _e113 = (*index);
    let _e115 = (*index);
    let _e119 = textureLoad(localLightDataTexture, vec2<i32>((_e113 & 255i), (_e115 >> u32(8i))), 0i);
    return _e119;
}

fn localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b(p_5: ptr<function, vec3<f32>>, range: ptr<function, f32>, tile: ptr<function, vec2<i32>>, ray_1: ptr<function, vec3<f32>>, g_1: ptr<function, f32>) -> vec3<f32> {
    var grid: vec4<f32>;
    var slices: vec4<f32>;
    var slice: i32;
    var local: i32;
    var cluster: i32;
    var ranges: vec4<f32>;
    var param_15: i32;
    var entry: vec2<f32>;
    var local_1: vec2<f32>;
    var first: i32;
    var count_1: i32;
    var sum_1: vec3<f32>;
    var k: i32;
    var item: i32;
    var i_1: i32;
    var param_16: i32;
    var source: vec4<f32>;
    var param_17: i32;
    var intensity: vec4<f32>;
    var param_18: i32;
    var delta: vec3<f32>;
    var d2_: f32;
    var r2_: f32;
    var toward: vec3<f32>;
    var ratio: f32;
    var cutoff: f32;
    var attenuation: f32;
    var cone: vec4<f32>;
    var param_19: i32;
    var outer: f32;
    var param_20: i32;
    var angle_1: f32;
    var param_21: f32;
    var param_22: f32;

    let _e154 = unnamed.localLights[0i][0u];
    if (_e154 < 0.5f) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e158 = unnamed.localLights[1i];
    grid = _e158;
    let _e161 = unnamed.localLights[2i];
    slices = _e161;
    let _e162 = (*range);
    let _e164 = slices[0u];
    if (_e162 <= _e164) {
        local = 0i;
    } else {
        let _e166 = (*range);
        let _e168 = slices[0u];
        let _e172 = slices[1u];
        local = i32(floor((log((_e166 / _e168)) * _e172)));
    }
    let _e176 = local;
    slice = _e176;
    let _e177 = slice;
    let _e179 = grid[2u];
    if (_e177 >= i32(_e179)) {
        return vec3<f32>(0f, 0f, 0f);
    }
    let _e182 = slice;
    let _e184 = grid[1u];
    let _e188 = (*tile)[1u];
    let _e191 = grid[0u];
    let _e195 = (*tile)[0u];
    cluster = ((((_e182 * i32(_e184)) + _e188) * i32(_e191)) + _e195);
    let _e198 = grid[3u];
    let _e200 = cluster;
    param_15 = (i32(_e198) + (_e200 / 2i));
    let _e203 = lightTexel_u0028_i1_u003b((&param_15));
    ranges = _e203;
    let _e204 = cluster;
    if ((_e204 & 1i) == 0i) {
        let _e207 = ranges;
        local_1 = _e207.xy;
    } else {
        let _e209 = ranges;
        local_1 = _e209.zw;
    }
    let _e211 = local_1;
    entry = _e211;
    let _e213 = entry[0u];
    first = i32(_e213);
    let _e216 = entry[1u];
    count_1 = i32(_e216);
    sum_1 = vec3<f32>(0f, 0f, 0f);
    k = 0i;
    loop {
        let _e218 = k;
        let _e219 = count_1;
        if (_e218 < _e219) {
            let _e221 = first;
            let _e222 = k;
            item = (_e221 + _e222);
            let _e225 = slices[2u];
            let _e227 = item;
            param_16 = (i32(_e225) + (_e227 / 4i));
            let _e230 = lightTexel_u0028_i1_u003b((&param_16));
            let _e231 = item;
            let _e232 = (_e231 & 3i);
            i_1 = i32(select(select(select(_e230[0i], _e230[1i], (1i == _e232)), _e230[2i], (2i == _e232)), _e230[3i], (3i == _e232)));
            let _e248 = i_1;
            param_17 = (4i * _e248);
            let _e250 = lightTexel_u0028_i1_u003b((&param_17));
            source = _e250;
            let _e251 = i_1;
            param_18 = ((4i * _e251) + 1i);
            let _e254 = lightTexel_u0028_i1_u003b((&param_18));
            intensity = _e254;
            let _e255 = source;
            let _e257 = (*p_5);
            delta = (_e255.xyz - _e257);
            let _e259 = delta;
            let _e260 = delta;
            d2_ = dot(_e259, _e260);
            let _e263 = source[3u];
            let _e265 = source[3u];
            r2_ = (_e263 * _e265);
            let _e267 = d2_;
            let _e269 = d2_;
            let _e270 = r2_;
            if ((_e267 <= 0.00000000000000000001f) || (_e269 >= _e270)) {
                continue;
            }
            let _e273 = delta;
            let _e274 = d2_;
            toward = (_e273 * inverseSqrt(_e274));
            let _e277 = d2_;
            let _e278 = r2_;
            ratio = (_e277 / _e278);
            let _e280 = ratio;
            let _e281 = ratio;
            cutoff = max(0f, (1f - (_e280 * _e281)));
            let _e285 = cutoff;
            let _e286 = cutoff;
            let _e288 = d2_;
            attenuation = ((_e285 * _e286) / max(_e288, 0.01f));
            let _e292 = intensity[3u];
            if (_e292 > 0.5f) {
                let _e294 = i_1;
                param_19 = ((4i * _e294) + 2i);
                let _e297 = lightTexel_u0028_i1_u003b((&param_19));
                cone = _e297;
                let _e298 = i_1;
                param_20 = ((4i * _e298) + 3i);
                let _e301 = lightTexel_u0028_i1_u003b((&param_20));
                outer = _e301.x;
                let _e303 = cone;
                let _e305 = toward;
                angle_1 = dot(_e303.xyz, -(_e305));
                let _e308 = angle_1;
                let _e310 = cone[3u];
                if (_e308 <= _e310) {
                    continue;
                }
                let _e312 = outer;
                let _e314 = cone[3u];
                if (_e312 > _e314) {
                    let _e317 = cone[3u];
                    let _e318 = outer;
                    let _e319 = angle_1;
                    let _e321 = attenuation;
                    attenuation = (_e321 * smoothstep(_e317, _e318, _e319));
                }
            }
            let _e323 = intensity;
            let _e325 = attenuation;
            let _e327 = (*ray_1);
            let _e328 = toward;
            let _e330 = (*g_1);
            param_21 = _e330;
            param_22 = dot(_e327, _e328);
            let _e331 = phase_u0028_f1_u003b_f1_u003b((&param_21), (&param_22));
            let _e333 = sum_1;
            sum_1 = (_e333 + ((_e323.xyz * _e325) * _e331));
            continue;
        } else {
            break;
        }
        continuing {
            let _e335 = k;
            k = (_e335 + 1i);
        }
    }
    let _e337 = sum_1;
    return _e337;
}

fn cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b(p_6: ptr<function, vec3<f32>>, l: ptr<function, vec3<f32>>, time_2: ptr<function, f32>, layer_2: ptr<function, vec4<f32>>, motion_1: ptr<function, vec4<f32>>) -> f32 {
    var t_1: f32;
    var depth: f32;
    var param_23: vec2<f32>;
    var param_24: f32;
    var param_25: vec4<f32>;
    var param_26: vec4<f32>;
    var phi_242_: bool;
    var phi_250_: bool;

    let _e124 = (*layer_2)[1u];
    let _e125 = (_e124 <= 0f);
    phi_242_ = _e125;
    if !(_e125) {
        let _e128 = (*motion_1)[3u];
        phi_242_ = (_e128 <= 0f);
    }
    let _e131 = phi_242_;
    phi_250_ = _e131;
    if !(_e131) {
        let _e134 = (*l)[1u];
        phi_250_ = (_e134 <= 0.01f);
    }
    let _e137 = phi_250_;
    if _e137 {
        return 1f;
    }
    let _e139 = (*layer_2)[0u];
    let _e141 = (*layer_2)[1u];
    let _e145 = (*p_6)[1u];
    let _e148 = (*l)[1u];
    t_1 = (((_e139 + (0.5f * _e141)) - _e145) / _e148);
    let _e150 = t_1;
    if (_e150 <= 0f) {
        return 1f;
    }
    let _e152 = (*p_6);
    let _e154 = (*l);
    let _e156 = t_1;
    param_23 = (_e152.xz + (_e154.xz * _e156));
    let _e159 = (*time_2);
    param_24 = _e159;
    let _e160 = (*layer_2);
    param_25 = _e160;
    let _e161 = (*motion_1);
    param_26 = _e161;
    let _e162 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_23), (&param_24), (&param_25), (&param_26));
    let _e164 = (*layer_2)[3u];
    let _e167 = (*layer_2)[1u];
    let _e171 = (*l)[1u];
    depth = ((((_e162 * _e164) * _e167) * 0.6f) / _e171);
    let _e173 = depth;
    let _e177 = (*motion_1)[3u];
    return mix(1f, exp(-(_e173)), _e177);
}

fn sunShadow_u0028_vf3_u003b(p_7: ptr<function, vec3<f32>>) -> f32 {
    var count_2: i32;
    var c_2: vec4<f32>;
    var q_2: vec3<f32>;
    var uv: vec2<f32>;
    var depth_1: f32;
    var i_2: i32;
    var c_3: vec4<f32>;
    var uv_1: vec2<f32>;
    var z: f32;
    var phi_885_: bool;
    var phi_892_: bool;
    var phi_976_: bool;
    var phi_983_: bool;

    let _e124 = unnamed.cascadeView[3u];
    count_2 = i32(_e124);
    let _e126 = count_2;
    if (_e126 == 0i) {
        let _e130 = unnamed_1.fogMatrices[1i];
        let _e131 = (*p_7);
        c_2 = (_e130 * vec4<f32>(_e131.x, _e131.y, _e131.z, 1f));
        let _e137 = c_2;
        let _e140 = c_2[3u];
        q_2 = (_e137.xyz / vec3(_e140));
        let _e143 = q_2;
        uv = ((_e143.xy * 0.5f) + vec2(0.5f));
        let _e149 = uv[1u];
        uv[1u] = (1f - _e149);
        let _e152 = uv;
        let _e154 = any((_e152 < vec2<f32>(0f, 0f)));
        phi_885_ = _e154;
        if !(_e154) {
            let _e156 = uv;
            phi_885_ = any((_e156 > vec2<f32>(1f, 1f)));
        }
        let _e160 = phi_885_;
        phi_892_ = _e160;
        if !(_e160) {
            let _e163 = q_2[2u];
            phi_892_ = (_e163 > 1f);
        }
        let _e166 = phi_892_;
        if _e166 {
            return 1f;
        }
        let _e168 = q_2[2u];
        let _e170 = uv;
        let _e171 = textureSampleLevel(shadowMapTexture, shadowMapSampler, _e170, 0f);
        return step((_e168 - 0.0015f), _e171.x);
    }
    let _e174 = (*p_7);
    let _e177 = unnamed_1.fogData[0i];
    let _e181 = unnamed.cascadeView;
    depth_1 = dot((_e174 - _e177.xyz), _e181.xyz);
    i_2 = 0i;
    loop {
        let _e184 = i_2;
        if (_e184 < 4i) {
            let _e186 = i_2;
            let _e187 = count_2;
            if (_e186 >= _e187) {
                break;
            }
            let _e189 = depth_1;
            let _e190 = i_2;
            let _e193 = unnamed.cascadeSplits[_e190];
            if (_e189 > _e193) {
                continue;
            }
            let _e195 = i_2;
            let _e198 = unnamed.cascadeMatrices[_e195];
            let _e199 = (*p_7);
            c_3 = (_e198 * vec4<f32>(_e199.x, _e199.y, _e199.z, 1f));
            let _e205 = c_3;
            uv_1 = ((_e205.xy * 0.5f) + vec2(0.5f));
            let _e211 = uv_1[1u];
            uv_1[1u] = (1f - _e211);
            let _e214 = uv_1;
            let _e216 = any((_e214 < vec2<f32>(0f, 0f)));
            phi_976_ = _e216;
            if !(_e216) {
                let _e218 = uv_1;
                phi_976_ = any((_e218 > vec2<f32>(1f, 1f)));
            }
            let _e222 = phi_976_;
            phi_983_ = _e222;
            if !(_e222) {
                let _e225 = c_3[2u];
                phi_983_ = (_e225 > 1f);
            }
            let _e228 = phi_983_;
            if _e228 {
                return 1f;
            }
            let _e230 = c_3[2u];
            let _e231 = i_2;
            let _e234 = unnamed.cascadeTexels[_e231];
            let _e236 = i_2;
            let _e239 = unnamed.cascadeDepths[_e236];
            z = (_e230 - ((1.5f * _e234) / _e239));
            let _e242 = z;
            let _e243 = i_2;
            let _e246 = uv_1[0u];
            let _e248 = count_2;
            let _e252 = uv_1[1u];
            let _e254 = textureSampleLevel(shadowMapTexture, shadowMapSampler, vec2<f32>(((f32(_e243) + _e246) / f32(_e248)), _e252), 0f);
            return step(_e242, _e254.x);
        } else {
            break;
        }
        continuing {
            let _e257 = i_2;
            i_2 = (_e257 + 1i);
        }
    }
    return 1f;
}

fn dither_u0028_vf2_u003b(p_8: ptr<function, vec2<f32>>) -> f32 {
    let _e113 = (*p_8);
    return fract((52.982918f * fract(dot(_e113, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn unitOr_u0028_vf3_u003b_vf3_u003b(v: ptr<function, vec3<f32>>, fallback: ptr<function, vec3<f32>>) -> vec3<f32> {
    var length2_: f32;
    var local_2: vec3<f32>;

    let _e116 = (*v);
    let _e117 = (*v);
    length2_ = dot(_e116, _e117);
    let _e119 = length2_;
    if (_e119 > 0.00000000000000000001f) {
        let _e121 = (*v);
        let _e122 = length2_;
        local_2 = (_e121 * inverseSqrt(_e122));
    } else {
        let _e125 = (*fallback);
        local_2 = _e125;
    }
    let _e126 = local_2;
    return _e126;
}

fn main_1() {
    var size: vec2<i32>;
    var texel: vec2<i32>;
    var ndc: vec2<f32>;
    var d_1: f32;
    var sky_1: bool;
    var hit: vec4<f32>;
    var eye_1: vec3<f32>;
    var l_1: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec3<f32>;
    var sunScale: f32;
    var local_3: f32;
    var path: vec3<f32>;
    var dist_1: f32;
    var ray_2: vec3<f32>;
    var time_3: f32;
    var g_2: f32;
    var limit: f32;
    var steps: i32;
    var rows: vec2<f32>;
    var dt: f32;
    var offset: f32;
    var param_29: vec2<f32>;
    var grid_1: vec4<f32>;
    var tile_1: vec2<i32>;
    var volumes: i32;
    var clouds: bool;
    var sunPhase: f32;
    var param_30: f32;
    var param_31: f32;
    var haze: f32;
    var scattered: vec3<f32>;
    var transmittance: f32;
    var k_1: i32;
    var t_2: f32;
    var p_9: vec3<f32>;
    var fog: f32;
    var param_32: vec3<f32>;
    var extinction: f32;
    var albedo: vec3<f32>;
    var v_1: i32;
    var sphere: vec4<f32>;
    var material: vec4<f32>;
    var local_4: vec3<f32>;
    var r2_1: f32;
    var w: vec3<f32>;
    var billow: f32;
    var param_33: vec2<f32>;
    var param_34: vec2<f32>;
    var density: f32;
    var sun: f32;
    var param_35: vec3<f32>;
    var param_36: vec3<f32>;
    var param_37: vec3<f32>;
    var param_38: f32;
    var param_39: vec4<f32>;
    var param_40: vec4<f32>;
    var light: vec3<f32>;
    var param_41: vec3<f32>;
    var param_42: f32;
    var param_43: vec2<i32>;
    var param_44: vec3<f32>;
    var param_45: f32;
    var fade: f32;
    var lo_1: f32;
    var hi_1: f32;
    var start: f32;
    var end: f32;
    var horizon: f32;
    var cloudSteps: i32;
    var ct: f32;
    var cloudPhase: f32;
    var param_46: f32;
    var param_47: f32;
    var cloudLight: vec3<f32>;
    var cloudTransmittance: f32;
    var k_2: i32;
    var p_10: vec3<f32>;
    var h_3: f32;
    var cover_1: f32;
    var param_48: vec2<f32>;
    var param_49: f32;
    var param_50: vec4<f32>;
    var param_51: vec4<f32>;
    var density_1: f32;
    var param_52: f32;
    var above: f32;
    var sunlit_1: f32;
    var light_1: vec3<f32>;
    var s: f32;
    var reach: f32;
    var near: vec3<f32>;
    var sky_2: vec3<f32>;
    var sunlit_2: vec3<f32>;
    var param_53: vec3<f32>;
    var param_54: vec3<f32>;
    var param_55: vec3<f32>;
    var param_56: f32;
    var param_57: vec4<f32>;
    var param_58: vec4<f32>;
    var param_59: vec3<f32>;
    var param_60: f32;
    var param_61: vec2<i32>;
    var param_62: vec3<f32>;
    var param_63: f32;
    var drops: vec4<f32>;
    var param_64: vec3<f32>;
    var param_65: vec3<f32>;
    var param_66: f32;
    var param_67: f32;
    var param_68: vec3<f32>;
    var param_69: vec3<f32>;
    var radiance: vec3<f32>;
    var coverage: f32;
    var display: vec3<f32>;
    var local_5: vec3<f32>;
    var param_70: vec3<f32>;
    var phi_1395_: bool;
    var phi_1474_: bool;
    var phi_1610_: bool;
    var phi_1764_: bool;

    let _e229 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e229);
    let _e231 = gl_FragCoord_1;
    let _e234 = size;
    texel = min(vec2<i32>(_e231.xy), (_e234 - vec2(1i)));
    let _e238 = gl_FragCoord_1;
    let _e240 = size;
    ndc = (((_e238.xy / vec2<f32>(_e240)) * 2f) - vec2(1f));
    let _e247 = ndc[1u];
    ndc[1u] = -(_e247);
    let _e250 = texel;
    let _e251 = textureLoad(sceneDepthTexture, _e250, 0i);
    d_1 = _e251.x;
    let _e253 = d_1;
    sky_1 = (_e253 >= 0.9999998f);
    let _e257 = unnamed_1.fogMatrices[0i];
    let _e258 = ndc;
    let _e259 = d_1;
    hit = (_e257 * vec4<f32>(_e258.x, _e258.y, _e259, 1f));
    let _e266 = unnamed_1.fogData[0i];
    eye_1 = _e266.xyz;
    let _e270 = unnamed_1.fogData[1i];
    param_27 = _e270.xyz;
    param_28 = vec3<f32>(0f, 0f, 0f);
    let _e272 = unitOr_u0028_vf3_u003b_vf3_u003b((&param_27), (&param_28));
    l_1 = _e272;
    let _e273 = l_1;
    let _e274 = l_1;
    if (dot(_e273, _e274) > 0f) {
        let _e280 = unnamed_1.fogData[4i][0u];
        local_3 = _e280;
    } else {
        local_3 = 0f;
    }
    let _e281 = local_3;
    sunScale = _e281;
    let _e282 = hit;
    let _e285 = hit[3u];
    let _e288 = eye_1;
    path = ((_e282.xyz / vec3(_e285)) - _e288);
    let _e290 = path;
    dist_1 = length(_e290);
    let _e292 = dist_1;
    let _e294 = !((_e292 > 0.00001f));
    phi_1395_ = _e294;
    if !(_e294) {
        let _e296 = dist_1;
        phi_1395_ = !((_e296 < 1000000000000000000000000000000f));
    }
    let _e300 = phi_1395_;
    if _e300 {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    let _e301 = path;
    let _e302 = dist_1;
    ray_2 = (_e301 / vec3(_e302));
    let _e308 = unnamed_1.fogData[0i][3u];
    time_3 = _e308;
    let _e312 = unnamed_1.fogData[3i][2u];
    g_2 = _e312;
    let _e313 = dist_1;
    let _e317 = unnamed_1.fogData[3i][3u];
    limit = min(_e313, _e317);
    let _e322 = unnamed_1.fogData[4i][2u];
    steps = max(i32(_e322), 1i);
    let _e325 = gl_FragCoord_1;
    rows = _e325.xy;
    let _e328 = size[1u];
    let _e331 = rows[1u];
    rows[1u] = (f32(_e328) - _e331);
    let _e334 = limit;
    let _e335 = steps;
    dt = (_e334 / f32(_e335));
    let _e338 = rows;
    param_29 = _e338;
    let _e339 = dither_u0028_vf2_u003b((&param_29));
    offset = _e339;
    let _e342 = unnamed.localLights[1i];
    grid_1 = _e342;
    let _e343 = ndc;
    let _e347 = grid_1;
    let _e351 = grid_1;
    tile_1 = vec2<i32>(clamp(floor((((_e343 * 0.5f) + vec2(0.5f)) * _e347.xy)), vec2<f32>(0f, 0f), max((_e351.xy - vec2(1f)), vec2<f32>(0f, 0f))));
    let _e361 = unnamed_1.fogData[5i][3u];
    volumes = i32(_e361);
    let _e366 = unnamed_1.fogData[6i][1u];
    let _e367 = (_e366 > 0f);
    phi_1474_ = _e367;
    if _e367 {
        let _e371 = unnamed_1.fogData[7i][3u];
        phi_1474_ = (_e371 > 0f);
    }
    let _e374 = phi_1474_;
    clouds = _e374;
    let _e375 = sunScale;
    let _e377 = ray_2;
    let _e378 = l_1;
    let _e380 = g_2;
    param_30 = _e380;
    param_31 = dot(_e377, _e378);
    let _e381 = phase_u0028_f1_u003b_f1_u003b((&param_30), (&param_31));
    sunPhase = ((3.1415927f * _e375) * _e381);
    let _e386 = unnamed.weatherData[0i][3u];
    let _e391 = unnamed.weatherData[2i][2u];
    haze = ((0.012f * _e386) + (0.03f * _e391));
    scattered = vec3<f32>(0f, 0f, 0f);
    transmittance = 1f;
    k_1 = 0i;
    loop {
        let _e394 = k_1;
        if (_e394 < 256i) {
            let _e396 = k_1;
            let _e397 = steps;
            if (_e396 >= _e397) {
                break;
            }
            let _e399 = k_1;
            let _e401 = offset;
            let _e403 = dt;
            t_2 = ((f32(_e399) + _e401) * _e403);
            let _e405 = eye_1;
            let _e406 = ray_2;
            let _e407 = t_2;
            p_9 = (_e405 + (_e406 * _e407));
            let _e413 = unnamed_1.fogData[2i][3u];
            let _e417 = unnamed_1.fogData[3i][1u];
            let _e420 = p_9[1u];
            let _e424 = unnamed_1.fogData[3i][0u];
            fog = (_e413 * exp((-(_e417) * max((_e420 - _e424), 0f))));
            let _e430 = haze;
            if (_e430 > 0f) {
                let _e432 = haze;
                let _e433 = p_9;
                param_32 = _e433;
                let _e434 = shelterCover_u0028_vf3_u003b((&param_32));
                let _e437 = fog;
                fog = (_e437 + (_e432 * (1f - _e434)));
            }
            let _e439 = fog;
            extinction = _e439;
            let _e442 = unnamed_1.fogData[2i];
            let _e444 = fog;
            albedo = (_e442.xyz * _e444);
            v_1 = 0i;
            loop {
                let _e446 = v_1;
                if (_e446 < 8i) {
                    let _e448 = v_1;
                    let _e449 = volumes;
                    if (_e448 >= _e449) {
                        break;
                    }
                    let _e451 = v_1;
                    let _e456 = unnamed_1.fogData[(8i + (3i * _e451))];
                    sphere = _e456;
                    let _e457 = v_1;
                    let _e462 = unnamed_1.fogData[(9i + (3i * _e457))];
                    material = _e462;
                    let _e463 = p_9;
                    let _e464 = sphere;
                    local_4 = (_e463 - _e464.xyz);
                    let _e467 = local_4;
                    let _e468 = local_4;
                    let _e471 = sphere[3u];
                    let _e473 = sphere[3u];
                    r2_1 = (dot(_e467, _e468) / (_e471 * _e473));
                    let _e476 = r2_1;
                    let _e477 = (_e476 >= 1f);
                    phi_1610_ = _e477;
                    if !(_e477) {
                        let _e480 = material[3u];
                        phi_1610_ = (_e480 <= 0f);
                    }
                    let _e483 = phi_1610_;
                    if _e483 {
                        continue;
                    }
                    let _e484 = local_4;
                    let _e485 = v_1;
                    let _e490 = unnamed_1.fogData[(10i + (3i * _e485))];
                    let _e492 = time_3;
                    let _e496 = sphere[3u];
                    w = ((_e484 - (_e490.xyz * _e492)) * (3f / _e496));
                    let _e499 = w;
                    param_33 = (_e499.xz + vec2(1.7f));
                    let _e503 = noise2_u0028_vf2_u003b((&param_33));
                    let _e504 = w;
                    param_34 = ((_e504.xy * 1.3f) + vec2(4.1f));
                    let _e509 = noise2_u0028_vf2_u003b((&param_34));
                    billow = (0.5f * (_e503 + _e509));
                    let _e513 = material[3u];
                    let _e514 = r2_1;
                    let _e517 = r2_1;
                    let _e520 = billow;
                    density = (((_e513 * (1f - _e514)) * (1f - _e517)) * (0.3f + (1.4f * _e520)));
                    let _e524 = density;
                    let _e525 = extinction;
                    extinction = (_e525 + _e524);
                    let _e527 = material;
                    let _e529 = density;
                    let _e531 = albedo;
                    albedo = (_e531 + (_e527.xyz * _e529));
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e533 = v_1;
                    v_1 = (_e533 + 1i);
                }
            }
            let _e535 = extinction;
            if (_e535 <= 0.0000001f) {
                continue;
            }
            let _e537 = p_9;
            param_35 = _e537;
            let _e538 = sunShadow_u0028_vf3_u003b((&param_35));
            sun = _e538;
            let _e539 = clouds;
            let _e540 = sun;
            if (_e539 && (_e540 > 0f)) {
                let _e543 = p_9;
                param_36 = _e543;
                let _e544 = l_1;
                param_37 = _e544;
                let _e545 = time_3;
                param_38 = _e545;
                let _e548 = unnamed_1.fogData[6i];
                param_39 = _e548;
                let _e551 = unnamed_1.fogData[7i];
                param_40 = _e551;
                let _e552 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_36), (&param_37), (&param_38), (&param_39), (&param_40));
                let _e553 = sun;
                sun = (_e553 * _e552);
            }
            let _e555 = sunPhase;
            let _e556 = sun;
            let _e561 = unnamed_1.fogData[5i];
            light = (vec3((_e555 * _e556)) + _e561.xyz);
            let _e567 = unnamed_1.fogData[4i][1u];
            if (_e567 > 0f) {
                let _e572 = unnamed_1.fogData[4i][1u];
                let _e573 = p_9;
                param_41 = _e573;
                let _e574 = t_2;
                param_42 = _e574;
                let _e575 = tile_1;
                param_43 = _e575;
                let _e576 = ray_2;
                param_44 = _e576;
                let _e577 = g_2;
                param_45 = _e577;
                let _e578 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_41), (&param_42), (&param_43), (&param_44), (&param_45));
                let _e580 = light;
                light = (_e580 + (_e578 * _e572));
            }
            let _e582 = extinction;
            let _e584 = dt;
            fade = exp((-(_e582) * _e584));
            let _e587 = transmittance;
            let _e588 = albedo;
            let _e590 = light;
            let _e592 = fade;
            let _e595 = extinction;
            let _e598 = scattered;
            scattered = (_e598 + ((((_e588 * _e587) * _e590) * (1f - _e592)) / vec3(_e595)));
            let _e600 = fade;
            let _e601 = transmittance;
            transmittance = (_e601 * _e600);
            continue;
        } else {
            break;
        }
        continuing {
            let _e603 = k_1;
            k_1 = (_e603 + 1i);
        }
    }
    let _e605 = sky_1;
    let _e606 = clouds;
    let _e607 = (_e605 && _e606);
    phi_1764_ = _e607;
    if _e607 {
        let _e609 = ray_2[1u];
        phi_1764_ = (_e609 > 0.01f);
    }
    let _e612 = phi_1764_;
    if _e612 {
        let _e616 = unnamed_1.fogData[6i][0u];
        let _e618 = eye_1[1u];
        let _e621 = ray_2[1u];
        lo_1 = ((_e616 - _e618) / _e621);
        let _e626 = unnamed_1.fogData[6i][0u];
        let _e630 = unnamed_1.fogData[6i][1u];
        let _e633 = eye_1[1u];
        let _e636 = ray_2[1u];
        hi_1 = (((_e626 + _e630) - _e633) / _e636);
        let _e638 = lo_1;
        let _e639 = hi_1;
        start = max(min(_e638, _e639), 0f);
        let _e642 = lo_1;
        let _e643 = hi_1;
        let _e645 = start;
        let _e649 = unnamed_1.fogData[6i][1u];
        let _e652 = ray_2[1u];
        end = min(max(_e642, _e643), (_e645 + ((4f * _e649) / max(_e652, 0.2f))));
        let _e658 = ray_2[1u];
        horizon = smoothstep(0.01f, 0.12f, _e658);
        let _e660 = end;
        let _e661 = start;
        let _e663 = horizon;
        if ((_e660 > _e661) && (_e663 > 0f)) {
            let _e666 = steps;
            cloudSteps = max((_e666 / 2i), 4i);
            let _e669 = end;
            let _e670 = start;
            let _e672 = cloudSteps;
            ct = ((_e669 - _e670) / f32(_e672));
            let _e675 = sunScale;
            let _e677 = ray_2;
            let _e678 = l_1;
            param_46 = 0.5f;
            param_47 = dot(_e677, _e678);
            let _e680 = phase_u0028_f1_u003b_f1_u003b((&param_46), (&param_47));
            cloudPhase = ((3.1415927f * _e675) * (0.12f + _e680));
            cloudLight = vec3<f32>(0f, 0f, 0f);
            cloudTransmittance = 1f;
            k_2 = 0i;
            loop {
                let _e683 = k_2;
                if (_e683 < 128i) {
                    let _e685 = k_2;
                    let _e686 = cloudSteps;
                    if (_e685 >= _e686) {
                        break;
                    }
                    let _e688 = eye_1;
                    let _e689 = ray_2;
                    let _e690 = start;
                    let _e691 = k_2;
                    let _e693 = offset;
                    let _e695 = ct;
                    p_10 = (_e688 + (_e689 * (_e690 + ((f32(_e691) + _e693) * _e695))));
                    let _e701 = p_10[1u];
                    let _e705 = unnamed_1.fogData[6i][0u];
                    let _e710 = unnamed_1.fogData[6i][1u];
                    h_3 = ((_e701 - _e705) / _e710);
                    let _e712 = p_10;
                    param_48 = _e712.xz;
                    let _e714 = time_3;
                    param_49 = _e714;
                    let _e717 = unnamed_1.fogData[6i];
                    param_50 = _e717;
                    let _e720 = unnamed_1.fogData[7i];
                    param_51 = _e720;
                    let _e721 = cloudCover_u0028_vf2_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_48), (&param_49), (&param_50), (&param_51));
                    cover_1 = _e721;
                    let _e722 = horizon;
                    let _e723 = cover_1;
                    let _e725 = h_3;
                    param_52 = _e725;
                    let _e726 = cloudProfile_u0028_f1_u003b((&param_52));
                    let _e731 = unnamed_1.fogData[6i][3u];
                    density_1 = (((_e722 * _e723) * _e726) * _e731);
                    let _e733 = density_1;
                    if (_e733 <= 0.0000001f) {
                        continue;
                    }
                    let _e735 = cover_1;
                    let _e739 = unnamed_1.fogData[6i][3u];
                    let _e744 = unnamed_1.fogData[6i][1u];
                    let _e746 = h_3;
                    let _e752 = l_1[1u];
                    above = (((((_e735 * _e739) * _e744) * max((1f - _e746), 0f)) * 0.6f) / max(_e752, 0.05f));
                    let _e755 = above;
                    let _e758 = above;
                    let _e764 = l_1[1u];
                    sunlit_1 = (max(exp(-(_e755)), (0.3f * exp((-0.25f * _e758)))) * step(0f, _e764));
                    let _e767 = cloudPhase;
                    let _e768 = sunlit_1;
                    let _e773 = unnamed_1.fogData[5i];
                    light_1 = (vec3((_e767 * _e768)) + (_e773.xyz * 3f));
                    let _e777 = density_1;
                    let _e779 = ct;
                    s = exp((-(_e777) * _e779));
                    let _e782 = cloudTransmittance;
                    let _e783 = light_1;
                    let _e785 = s;
                    let _e788 = cloudLight;
                    cloudLight = (_e788 + ((_e783 * _e782) * (1f - _e785)));
                    let _e790 = s;
                    let _e791 = cloudTransmittance;
                    cloudTransmittance = (_e791 * _e790);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e793 = k_2;
                    k_2 = (_e793 + 1i);
                }
            }
            let _e795 = transmittance;
            let _e796 = cloudLight;
            let _e798 = scattered;
            scattered = (_e798 + (_e796 * _e795));
            let _e800 = cloudTransmittance;
            let _e801 = transmittance;
            transmittance = (_e801 * _e800);
        }
    }
    let _e806 = unnamed.weatherData[0i][3u];
    let _e810 = unnamed.weatherData[2i][2u];
    if ((_e806 + _e810) > 0f) {
        let _e813 = dist_1;
        reach = min(_e813, 3f);
        let _e815 = eye_1;
        let _e816 = ray_2;
        let _e817 = reach;
        near = (_e815 + (_e816 * _e817));
        let _e822 = unnamed_1.fogData[5i];
        let _e828 = unnamed.weatherData[1i][2u];
        let _e831 = unnamed.weatherData[3i];
        sky_2 = ((_e822.xyz * 3.1415927f) + (_e831.xyz * _e828));
        let _e835 = near;
        param_53 = _e835;
        let _e836 = sunShadow_u0028_vf3_u003b((&param_53));
        let _e839 = l_1[1u];
        sunlit_2 = vec3(((0.5f * _e836) * max(_e839, 0f)));
        let _e843 = clouds;
        if _e843 {
            let _e844 = near;
            param_54 = _e844;
            let _e845 = l_1;
            param_55 = _e845;
            let _e846 = time_3;
            param_56 = _e846;
            let _e849 = unnamed_1.fogData[6i];
            param_57 = _e849;
            let _e852 = unnamed_1.fogData[7i];
            param_58 = _e852;
            let _e853 = cloudShadow_u0028_vf3_u003b_vf3_u003b_f1_u003b_vf4_u003b_vf4_u003b((&param_54), (&param_55), (&param_56), (&param_57), (&param_58));
            let _e854 = sunlit_2;
            sunlit_2 = (_e854 * _e853);
        }
        let _e859 = unnamed_1.fogData[4i][1u];
        if (_e859 > 0f) {
            let _e864 = unnamed_1.fogData[4i][1u];
            let _e866 = near;
            param_59 = _e866;
            let _e867 = reach;
            param_60 = _e867;
            let _e868 = tile_1;
            param_61 = _e868;
            let _e869 = ray_2;
            param_62 = _e869;
            param_63 = 0f;
            let _e870 = localScatter_u0028_vf3_u003b_f1_u003b_vi2_u003b_vf3_u003b_f1_u003b((&param_59), (&param_60), (&param_61), (&param_62), (&param_63));
            let _e872 = sky_2;
            sky_2 = (_e872 + (_e870 * (_e864 * 4f)));
        }
        let _e874 = eye_1;
        param_64 = _e874;
        let _e875 = ray_2;
        param_65 = _e875;
        let _e876 = dist_1;
        param_66 = _e876;
        let _e877 = time_3;
        param_67 = _e877;
        let _e878 = sky_2;
        param_68 = _e878;
        let _e879 = sunlit_2;
        param_69 = _e879;
        let _e880 = precipitation_u0028_vf3_u003b_vf3_u003b_f1_u003b_f1_u003b_vf3_u003b_vf3_u003b((&param_64), (&param_65), (&param_66), (&param_67), (&param_68), (&param_69));
        drops = _e880;
        let _e881 = scattered;
        let _e883 = drops[3u];
        let _e886 = drops;
        scattered = ((_e881 * (1f - _e883)) + _e886.xyz);
        let _e890 = drops[3u];
        let _e892 = transmittance;
        transmittance = (_e892 * (1f - _e890));
    }
    let _e894 = scattered;
    let _e898 = unnamed_1.fogData[1i][3u];
    radiance = (_e894 * _e898);
    let _e903 = unnamed_1.fogData[4i][3u];
    if (_e903 > 0.5f) {
        let _e905 = radiance;
        let _e908 = clamp(_e905, vec3(0f), vec3(65504f));
        let _e909 = transmittance;
        pixel = vec4<f32>(_e908.x, _e908.y, _e908.z, _e909);
        return;
    }
    let _e914 = transmittance;
    coverage = (1f - _e914);
    let _e916 = coverage;
    if (_e916 > 0.00001f) {
        let _e918 = radiance;
        let _e919 = coverage;
        param_70 = (_e918 / vec3(_e919));
        let _e922 = linearToSrgb_u0028_vf3_u003b((&param_70));
        let _e923 = coverage;
        local_5 = (_e922 * _e923);
    } else {
        local_5 = vec3<f32>(0f, 0f, 0f);
    }
    let _e925 = local_5;
    display = _e925;
    let _e926 = display;
    let _e927 = offset;
    let _e930 = coverage;
    let _e935 = max((_e926 + vec3((((_e927 - 0.5f) / 255f) * _e930))), vec3(0f));
    let _e936 = transmittance;
    pixel = vec4<f32>(_e935.x, _e935.y, _e935.z, _e936);
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
