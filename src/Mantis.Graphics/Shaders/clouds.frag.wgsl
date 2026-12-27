struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 68>,
}

@group(3) @binding(0)
var<uniform> unnamed: Fog;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(2) @binding(2)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(3)
var cloudNoiseSampler: sampler;

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h: f32;
    var q: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local: f32;
    var density: f32;

    let _e145 = (*p)[1u];
    let _e149 = unnamed.fogData[6i][0u];
    let _e154 = unnamed.fogData[6i][1u];
    h = ((_e145 - _e149) / _e154);
    let _e156 = h;
    let _e158 = h;
    if ((_e156 <= 0f) || (_e158 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e162 = (*p)[0u];
    let _e166 = unnamed.fogData[7i][0u];
    let _e169 = (*p)[1u];
    let _e173 = unnamed.fogData[6i][0u];
    let _e176 = (*p)[2u];
    let _e180 = unnamed.fogData[7i][1u];
    let _e186 = unnamed.fogData[7i][2u];
    q = (vec3<f32>((_e162 - _e166), (_e169 - _e173), (_e176 - _e180)) / vec3(_e186));
    let _e189 = q;
    let _e191 = (_e189.xz * 0.23f);
    let _e195 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e191.x, _e191.y, 0.13f), 0f);
    let _e198 = q;
    let _e201 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e198.xz) * 0.57f);
    let _e205 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e201.x, _e201.y, 0.71f), 0f);
    field = ((0.62f * _e195.w) + (0.38f * _e205.w));
    let _e209 = field;
    let _e213 = unnamed.fogData[50i][0u];
    let _e218 = unnamed.fogData[50i][1u];
    place = clamp(((_e209 - _e213) * _e218), 0f, 1f);
    let _e221 = place;
    if (_e221 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e223 = place;
    let _e227 = unnamed.fogData[49i][0u];
    top = (0.25f + (_e223 * mix(0.25f, 0.75f, _e227)));
    let _e231 = h;
    let _e232 = top;
    y = (_e231 / _e232);
    let _e234 = y;
    if (_e234 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e239 = unnamed.fogData[49i][0u];
    let _e241 = h;
    spread = (smoothstep(0.55f, 1f, _e239) * smoothstep(0.6f, 0.85f, _e241));
    let _e244 = h;
    let _e248 = unnamed.fogData[49i][0u];
    let _e253 = unnamed.fogData[49i][0u];
    let _e255 = q;
    let _e257 = (_e255.xz * 0.9f);
    let _e261 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e257.x, _e257.y, 0.37f), 0f);
    fold = (_e244 - (((0.1f * _e248) * _e253) * _e261.x));
    let _e265 = place;
    let _e267 = spread;
    let _e268 = place;
    let _e271 = y;
    let _e272 = y;
    let _e279 = unnamed.fogData[49i][0u];
    let _e284 = unnamed.fogData[49i][0u];
    let _e287 = fold;
    body = ((mix(sqrt(_e265), 1f, (_e267 * _e268)) * (1f - (_e271 * _e272))) * smoothstep(0f, (0.05f + ((0.12f * _e279) * _e284)), _e287));
    let _e290 = body;
    if (_e290 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e295 = unnamed.fogData[49i][1u];
    let _e298 = q[1u];
    q[1u] = (_e298 - (0.1f * _e295));
    let _e301 = body;
    let _e302 = q;
    let _e304 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e302 * 0.62f), 0f);
    left = (_e301 - (0.7f * (1f - _e304.x)));
    let _e309 = left;
    if (_e309 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e311 = (*detail);
    if (_e311 > 0i) {
        let _e313 = (*detail);
        if (_e313 > 1i) {
            let _e315 = q;
            let _e317 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e315 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local = (1f - _e317.y);
        } else {
            local = 0.45f;
        }
        let _e320 = local;
        let _e322 = left;
        left = (_e322 - (0.3f * _e320));
    }
    let _e327 = unnamed.fogData[6i][3u];
    let _e328 = left;
    let _e335 = unnamed.fogData[49i][0u];
    let _e338 = h;
    density = ((_e327 * clamp((7f * _e328), 0f, 1f)) * mix((0.6f - (0.35f * _e335)), 1f, smoothstep(0f, 0.3f, _e338)));
    let _e342 = density;
    let _e347 = unnamed.fogData[6i][3u];
    let _e351 = unnamed.fogData[6i][1u];
    let _e353 = top;
    let _e354 = h;
    let _e357 = place;
    return vec2<f32>(max(_e342, 0f), (((_e347 * _e351) * (_e353 - _e354)) * _e357));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e133 = (*g);
    let _e134 = (*g);
    let _e137 = (*g);
    let _e139 = (*c);
    d = ((1f + (_e133 * _e134)) - ((2f * _e137) * _e139));
    let _e142 = (*g);
    let _e143 = (*g);
    let _e146 = d;
    let _e148 = d;
    return ((1f - (_e142 * _e143)) / ((12.566371f * _e146) * sqrt(_e148)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye: ptr<function, vec3<f32>>, ray: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset: ptr<function, f32>) -> vec4<f32> {
    var l: vec3<f32>;
    var local_1: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun: vec3<f32>;
    var local_2: vec3<f32>;
    var reach: f32;
    var ratio: f32;
    var behind: f32;
    var grow: f32;
    var t: f32;
    var inside: i32;
    var light: vec3<f32>;
    var clear: f32;
    var far: f32;
    var round_: vec3<f32>;
    var param: f32;
    var param_1: f32;
    var param_2: f32;
    var param_3: f32;
    var param_4: f32;
    var param_5: f32;
    var param_6: f32;
    var param_7: f32;
    var k: i32;
    var dt: f32;
    var p_1: vec3<f32>;
    var param_8: vec3<f32>;
    var param_9: i32;
    var here: vec2<f32>;
    var param_10: vec3<f32>;
    var param_11: i32;
    var density_1: f32;
    var local_3: i32;
    var depth: f32;
    var at: f32;
    var stride: f32;
    var n: i32;
    var param_12: vec3<f32>;
    var param_13: i32;
    var beam: vec3<f32>;
    var lit: vec3<f32>;
    var pass_: f32;
    var share: f32;
    var cover: f32;
    var away: f32;
    var seen: f32;

    let _e183 = unnamed.fogData[1i];
    let _e187 = unnamed.fogData[1i];
    if (dot(_e183.xyz, _e187.xyz) > 0.000000000001f) {
        let _e193 = unnamed.fogData[1i];
        local_1 = normalize(_e193.xyz);
    } else {
        local_1 = vec3<f32>(0f, 0f, 0f);
    }
    let _e196 = local_1;
    l = _e196;
    let _e200 = unnamed.fogData[4i][2u];
    steps = floor((24f + (2f * _e200)));
    let _e204 = (*ray);
    let _e205 = l;
    facing = dot(_e204, _e205);
    let _e208 = l[1u];
    if (_e208 > 0f) {
        let _e213 = unnamed.fogData[4i][0u];
        let _e217 = unnamed.fogData[48i];
        let _e221 = l[1u];
        local_2 = ((_e217.xyz * (3.1415927f * _e213)) * smoothstep(0f, 0.02f, _e221));
    } else {
        local_2 = vec3<f32>(0f, 0f, 0f);
    }
    let _e224 = local_2;
    sun = _e224;
    let _e226 = (*span)[1u];
    let _e228 = (*span)[0u];
    reach = (_e226 - _e228);
    let _e231 = (*span)[1u];
    let _e233 = (*span)[0u];
    let _e235 = (*span)[1u];
    ratio = clamp((_e231 / max(_e233, (0.02f * _e235))), 1.01f, 50f);
    let _e241 = (*span)[0u];
    let _e242 = reach;
    let _e243 = ratio;
    behind = (_e241 - (_e242 / (_e243 - 1f)));
    let _e247 = ratio;
    let _e248 = steps;
    grow = (pow(_e247, (1f / _e248)) - 1f);
    let _e253 = (*span)[0u];
    let _e254 = (*offset);
    let _e256 = (*span)[0u];
    let _e257 = behind;
    let _e260 = grow;
    t = (_e253 + ((_e254 * (_e256 - _e257)) * _e260));
    inside = 0i;
    light = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param = 0.78f;
    let _e263 = facing;
    param_1 = _e263;
    let _e264 = cloudPhase_u0028_f1_u003b_f1_u003b((&param), (&param_1));
    param_2 = -0.25f;
    let _e266 = facing;
    param_3 = _e266;
    let _e267 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_2), (&param_3));
    param_4 = 0.4f;
    let _e270 = facing;
    param_5 = _e270;
    let _e271 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_4), (&param_5));
    param_6 = -0.12f;
    let _e273 = facing;
    param_7 = _e273;
    let _e274 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_6), (&param_7));
    round_ = vec3<f32>(((0.68f * _e264) + (0.32f * _e267)), ((0.68f * _e271) + (0.32f * _e274)), 0.07957747f);
    k = 0i;
    loop {
        let _e278 = k;
        if (_e278 < 640i) {
            let _e280 = t;
            let _e282 = (*span)[1u];
            let _e284 = clear;
            if ((_e280 >= _e282) || (_e284 < 0.01f)) {
                break;
            }
            let _e287 = t;
            let _e288 = behind;
            let _e290 = grow;
            dt = ((_e287 - _e288) * _e290);
            let _e292 = (*eye);
            let _e293 = (*ray);
            let _e294 = t;
            p_1 = (_e292 + (_e293 * _e294));
            let _e297 = inside;
            if (_e297 == 0i) {
                let _e299 = p_1;
                param_8 = _e299;
                param_9 = 0i;
                let _e300 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_8), (&param_9));
                if (_e300.x <= 0f) {
                    let _e303 = dt;
                    let _e304 = t;
                    t = (_e304 + _e303);
                } else {
                    inside = 8i;
                    let _e306 = t;
                    let _e307 = dt;
                    let _e311 = (*span)[0u];
                    let _e312 = (*offset);
                    let _e314 = dt;
                    t = max((_e306 - (0.75f * _e307)), (_e311 + ((_e312 * 0.25f) * _e314)));
                }
                continue;
            }
            let _e318 = dt;
            let _e321 = (*span)[1u];
            let _e322 = t;
            dt = min((0.25f * _e318), (_e321 - _e322));
            let _e325 = t;
            let _e326 = behind;
            let _e329 = grow;
            let _e331 = t;
            t = (_e331 + ((0.25f * (_e325 - _e326)) * _e329));
            let _e333 = p_1;
            param_10 = _e333;
            param_11 = 2i;
            let _e334 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_10), (&param_11));
            here = _e334;
            let _e336 = here[0u];
            density_1 = _e336;
            let _e337 = density_1;
            if (_e337 > 0f) {
                local_3 = 8i;
            } else {
                let _e339 = inside;
                local_3 = (_e339 - 1i);
            }
            let _e341 = local_3;
            inside = _e341;
            let _e342 = density_1;
            if (_e342 <= 0f) {
                continue;
            }
            depth = 0f;
            at = 0f;
            let _e347 = unnamed.fogData[6i][1u];
            stride = (0.035f * _e347);
            let _e350 = sun[0u];
            let _e352 = sun[1u];
            let _e355 = sun[2u];
            if (((_e350 + _e352) + _e355) > 0f) {
                n = 0i;
                loop {
                    let _e358 = n;
                    if (_e358 < 6i) {
                        let _e360 = p_1;
                        let _e361 = l;
                        let _e362 = at;
                        let _e363 = stride;
                        let _e368 = n;
                        param_12 = (_e360 + (_e361 * (_e362 + (0.5f * _e363))));
                        param_13 = select(1i, 2i, (_e368 < 2i));
                        let _e371 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_12), (&param_13));
                        let _e373 = stride;
                        let _e375 = depth;
                        depth = (_e375 + (_e371.x * _e373));
                        let _e377 = stride;
                        let _e378 = at;
                        at = (_e378 + _e377);
                        let _e380 = stride;
                        stride = (_e380 * 1.75f);
                        continue;
                    } else {
                        break;
                    }
                    continuing {
                        let _e382 = n;
                        n = (_e382 + 1i);
                    }
                }
            }
            let _e384 = depth;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e384))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e389 = sun;
            let _e390 = beam;
            let _e391 = round_;
            lit = (_e389 * dot(_e390, _e391));
            let _e396 = unnamed.fogData[5i];
            let _e400 = unnamed.fogData[52i];
            let _e404 = here[1u];
            let _e410 = lit;
            lit = (_e410 + ((_e396.xyz + _e400.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e404))))));
            let _e412 = density_1;
            let _e414 = dt;
            pass_ = exp((-(_e412) * _e414));
            let _e417 = clear;
            let _e418 = pass_;
            share = (_e417 * (1f - _e418));
            let _e421 = share;
            let _e422 = lit;
            let _e424 = light;
            light = (_e424 + (_e422 * _e421));
            let _e426 = share;
            let _e427 = p_1;
            let _e428 = (*eye);
            let _e431 = far;
            far = (_e431 + (_e426 * distance(_e427, _e428)));
            let _e433 = pass_;
            let _e434 = clear;
            clear = (_e434 * _e433);
            continue;
        } else {
            break;
        }
        continuing {
            let _e436 = k;
            k = (_e436 + 1i);
        }
    }
    let _e438 = clear;
    cover = (1f - _e438);
    let _e440 = cover;
    if (_e440 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e442 = far;
    let _e443 = cover;
    let _e448 = unnamed.fogData[49i][2u];
    away = ((_e442 / _e443) / _e448);
    let _e450 = away;
    let _e452 = away;
    let _e455 = away;
    seen = (exp(((-6f * _e450) * _e452)) * (1f - smoothstep(0.75f, 1f, _e455)));
    let _e459 = light;
    let _e460 = seen;
    let _e461 = (_e459 * _e460);
    let _e462 = cover;
    let _e463 = seen;
    return vec4<f32>(_e461.x, _e461.y, _e461.z, (1f - (_e462 * _e463)));
}

fn dither_u0028_vf2_u003b(p_2: ptr<function, vec2<f32>>) -> f32 {
    let _e131 = (*p_2);
    return fract((52.982918f * fract(dot(_e131, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_1: ptr<function, vec3<f32>>, ray_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low: f32;
    var high: f32;
    var local_4: vec2<f32>;
    var a: f32;
    var b: f32;

    let _e140 = unnamed.fogData[6i][0u];
    let _e142 = (*eye_1)[1u];
    low = (_e140 - _e142);
    let _e144 = low;
    let _e148 = unnamed.fogData[6i][1u];
    high = (_e144 + _e148);
    let _e151 = (*ray_1)[1u];
    if (abs(_e151) < 0.00001f) {
        let _e154 = low;
        let _e156 = high;
        if ((_e154 < 0f) && (_e156 > 0f)) {
            let _e162 = unnamed.fogData[49i][2u];
            local_4 = vec2<f32>(0f, _e162);
        } else {
            local_4 = vec2<f32>(0f, 0f);
        }
        let _e164 = local_4;
        return _e164;
    }
    let _e165 = low;
    let _e167 = (*ray_1)[1u];
    a = (_e165 / _e167);
    let _e169 = high;
    let _e171 = (*ray_1)[1u];
    b = (_e169 / _e171);
    let _e173 = a;
    let _e174 = b;
    let _e177 = a;
    let _e178 = b;
    let _e183 = unnamed.fogData[49i][2u];
    return vec2<f32>(max(min(_e173, _e174), 0f), min(max(_e177, _e178), _e183));
}

fn shadow_u0028_vf2_u003b(texel: ptr<function, vec2<f32>>) -> vec4<f32> {
    var l_1: vec3<f32>;
    var p_3: vec3<f32>;
    var along: vec3<f32>;
    var part: vec4<f32>;
    var k_1: i32;
    var param_14: vec3<f32>;
    var param_15: i32;

    let _e140 = unnamed.fogData[1i];
    l_1 = normalize(_e140.xyz);
    let _e146 = unnamed.fogData[51i][0u];
    let _e148 = (*texel)[0u];
    let _e152 = unnamed.fogData[51i][2u];
    let _e158 = unnamed.fogData[6i][0u];
    let _e162 = unnamed.fogData[51i][1u];
    let _e164 = (*texel)[1u];
    let _e168 = unnamed.fogData[51i][2u];
    p_3 = vec3<f32>((_e146 + (_e148 / _e152)), _e158, (_e162 + (_e164 / _e168)));
    let _e172 = l_1;
    let _e176 = unnamed.fogData[6i][1u];
    let _e178 = l_1[1u];
    along = (_e172 * (_e176 / _e178));
    part = vec4<f32>(0f, 0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e181 = k_1;
        if (_e181 < 32i) {
            let _e183 = k_1;
            let _e184 = (_e183 / 8i);
            let _e185 = p_3;
            let _e186 = along;
            let _e187 = k_1;
            param_14 = (_e185 + (_e186 * ((f32(_e187) + 0.5f) / 32f)));
            param_15 = 1i;
            let _e193 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_14), (&param_15));
            let _e196 = part[_e184];
            part[_e184] = (_e196 + _e193.x);
            continue;
        } else {
            break;
        }
        continuing {
            let _e199 = k_1;
            k_1 = (_e199 + 1i);
        }
    }
    let _e201 = along;
    let _e204 = part;
    part = (_e204 * (length(_e201) / 32f));
    let _e207 = part[0u];
    let _e209 = part[1u];
    let _e212 = part[2u];
    let _e215 = part[3u];
    let _e218 = part[1u];
    let _e220 = part[2u];
    let _e223 = part[3u];
    let _e226 = part[2u];
    let _e228 = part[3u];
    let _e231 = part[3u];
    return vec4<f32>((((_e207 + _e209) + _e212) + _e215), ((_e218 + _e220) + _e223), (_e226 + _e228), _e231);
}

fn random3_u0028_vi3_u003b_i1_u003b_u1_u003b(cell: ptr<function, vec3<i32>>, cells: ptr<function, i32>, seed: ptr<function, u32>) -> vec3<f32> {
    var v: vec3<u32>;

    let _e134 = (*cell);
    let _e135 = (*cells);
    let _e139 = (*cells);
    let _e143 = (*seed);
    let _e144 = (*seed);
    let _e146 = (*seed);
    v = ((bitcast<vec3<u32>>((_e134 + vec3(_e135))) % vec3(bitcast<u32>(_e139))) + vec3<u32>(_e143, (_e144 * 7u), (_e146 * 13u)));
    let _e150 = v;
    v = ((_e150 * vec3(1664525u)) + vec3(1013904223u));
    let _e156 = v[1u];
    let _e158 = v[2u];
    let _e161 = v[0u];
    v[0u] = (_e161 + (_e156 * _e158));
    let _e165 = v[2u];
    let _e167 = v[0u];
    let _e170 = v[1u];
    v[1u] = (_e170 + (_e165 * _e167));
    let _e174 = v[0u];
    let _e176 = v[1u];
    let _e179 = v[2u];
    v[2u] = (_e179 + (_e174 * _e176));
    let _e182 = v;
    let _e186 = v;
    v = (_e186 ^ (_e182 >> vec3<u32>(vec3(16u))));
    let _e189 = v[1u];
    let _e191 = v[2u];
    let _e194 = v[0u];
    v[0u] = (_e194 + (_e189 * _e191));
    let _e198 = v[2u];
    let _e200 = v[0u];
    let _e203 = v[1u];
    v[1u] = (_e203 + (_e198 * _e200));
    let _e207 = v[0u];
    let _e209 = v[1u];
    let _e212 = v[2u];
    v[2u] = (_e212 + (_e207 * _e209));
    let _e215 = v;
    return (vec3<f32>((_e215 >> vec3<u32>(vec3(8u)))) / vec3(16777216f));
}

fn cellular_u0028_vf3_u003b_i1_u003b_u1_u003b(p_4: ptr<function, vec3<f32>>, cells_1: ptr<function, i32>, seed_1: ptr<function, u32>) -> f32 {
    var home: vec3<i32>;
    var f: vec3<f32>;
    var least: f32;
    var z: i32;
    var y_1: i32;
    var x: i32;
    var side: vec3<i32>;
    var d_1: vec3<f32>;
    var param_16: vec3<i32>;
    var param_17: i32;
    var param_18: u32;

    let _e144 = (*cells_1);
    let _e146 = (*p_4);
    (*p_4) = (_e146 * f32(_e144));
    let _e148 = (*p_4);
    home = vec3<i32>(floor(_e148));
    let _e151 = (*p_4);
    let _e152 = home;
    f = (_e151 - vec3<f32>(_e152));
    least = 1f;
    z = -1i;
    loop {
        let _e155 = z;
        if (_e155 <= 1i) {
            y_1 = -1i;
            loop {
                let _e157 = y_1;
                if (_e157 <= 1i) {
                    x = -1i;
                    loop {
                        let _e159 = x;
                        if (_e159 <= 1i) {
                            let _e161 = x;
                            let _e162 = y_1;
                            let _e163 = z;
                            side = vec3<i32>(_e161, _e162, _e163);
                            let _e165 = side;
                            let _e167 = home;
                            let _e168 = side;
                            param_16 = (_e167 + _e168);
                            let _e170 = (*cells_1);
                            param_17 = _e170;
                            let _e171 = (*seed_1);
                            param_18 = _e171;
                            let _e172 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_16), (&param_17), (&param_18));
                            let _e174 = f;
                            d_1 = ((vec3<f32>(_e165) + _e172) - _e174);
                            let _e176 = least;
                            let _e177 = d_1;
                            let _e178 = d_1;
                            least = min(_e176, dot(_e177, _e178));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e181 = x;
                            x = (_e181 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e183 = y_1;
                    y_1 = (_e183 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e185 = z;
            z = (_e185 + 1i);
        }
    }
    let _e187 = least;
    return (1f - sqrt(_e187));
}

fn gradient_u0028_vf3_u003b_i1_u003b_u1_u003b(p_5: ptr<function, vec3<f32>>, cells_2: ptr<function, i32>, seed_2: ptr<function, u32>) -> f32 {
    var home_1: vec3<i32>;
    var f_1: vec3<f32>;
    var s: vec3<f32>;
    var i: i32;
    var side_1: vec3<i32>;
    var corner: array<f32, 8>;
    var param_19: vec3<i32>;
    var param_20: i32;
    var param_21: u32;

    let _e142 = (*cells_2);
    let _e144 = (*p_5);
    (*p_5) = (_e144 * f32(_e142));
    let _e146 = (*p_5);
    home_1 = vec3<i32>(floor(_e146));
    let _e149 = (*p_5);
    let _e150 = home_1;
    f_1 = (_e149 - vec3<f32>(_e150));
    let _e153 = f_1;
    let _e154 = f_1;
    let _e156 = f_1;
    let _e158 = f_1;
    let _e159 = f_1;
    s = (((_e153 * _e154) * _e156) * ((_e158 * ((_e159 * 6f) - vec3(15f))) + vec3(10f)));
    i = 0i;
    loop {
        let _e167 = i;
        if (_e167 < 8i) {
            let _e169 = i;
            let _e171 = i;
            let _e175 = i;
            side_1 = vec3<i32>((_e169 & 1i), ((_e171 >> u32(1i)) & 1i), (_e175 >> u32(2i)));
            let _e179 = i;
            let _e180 = home_1;
            let _e181 = side_1;
            param_19 = (_e180 + _e181);
            let _e183 = (*cells_2);
            param_20 = _e183;
            let _e184 = (*seed_2);
            param_21 = _e184;
            let _e185 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_19), (&param_20), (&param_21));
            let _e189 = f_1;
            let _e190 = side_1;
            corner[_e179] = dot(((_e185 * 2f) - vec3(1f)), (_e189 - vec3<f32>(_e190)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e195 = i;
            i = (_e195 + 1i);
        }
    }
    let _e198 = corner[0i];
    let _e200 = corner[1i];
    let _e202 = s[0u];
    let _e205 = corner[2i];
    let _e207 = corner[3i];
    let _e209 = s[0u];
    let _e212 = s[1u];
    let _e215 = corner[4i];
    let _e217 = corner[5i];
    let _e219 = s[0u];
    let _e222 = corner[6i];
    let _e224 = corner[7i];
    let _e226 = s[0u];
    let _e229 = s[1u];
    let _e232 = s[2u];
    return mix(mix(mix(_e198, _e200, _e202), mix(_e205, _e207, _e209), _e212), mix(mix(_e215, _e217, _e219), mix(_e222, _e224, _e226), _e229), _e232);
}

fn noise_u0028_vf3_u003b(p_6: ptr<function, vec3<f32>>) -> vec4<f32> {
    var smooth1_: f32;
    var param_22: vec3<f32>;
    var param_23: i32;
    var param_24: u32;
    var param_25: vec3<f32>;
    var param_26: i32;
    var param_27: u32;
    var param_28: vec3<f32>;
    var param_29: i32;
    var param_30: u32;
    var round1_: f32;
    var param_31: vec3<f32>;
    var param_32: i32;
    var param_33: u32;
    var param_34: vec3<f32>;
    var param_35: i32;
    var param_36: u32;
    var param_37: vec3<f32>;
    var param_38: i32;
    var param_39: u32;
    var wear: f32;
    var param_40: vec3<f32>;
    var param_41: i32;
    var param_42: u32;
    var param_43: vec3<f32>;
    var param_44: i32;
    var param_45: u32;
    var param_46: vec3<f32>;
    var param_47: i32;
    var param_48: u32;
    var place_1: f32;
    var param_49: vec3<f32>;
    var param_50: i32;
    var param_51: u32;
    var param_52: vec3<f32>;
    var param_53: i32;
    var param_54: u32;
    var mass: f32;
    var shape: f32;
    var param_55: vec3<i32>;
    var param_56: i32;
    var param_57: u32;

    let _e173 = (*p_6);
    param_22 = _e173;
    param_23 = 4i;
    param_24 = 3u;
    let _e174 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_22), (&param_23), (&param_24));
    let _e175 = (*p_6);
    param_25 = _e175;
    param_26 = 8i;
    param_27 = 5u;
    let _e176 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_25), (&param_26), (&param_27));
    let _e179 = (*p_6);
    param_28 = _e179;
    param_29 = 16i;
    param_30 = 7u;
    let _e180 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_28), (&param_29), (&param_30));
    smooth1_ = ((_e174 + (0.5f * _e176)) + (0.25f * _e180));
    let _e183 = (*p_6);
    param_31 = _e183;
    param_32 = 4i;
    param_33 = 11u;
    let _e184 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_31), (&param_32), (&param_33));
    let _e186 = (*p_6);
    param_34 = _e186;
    param_35 = 8i;
    param_36 = 13u;
    let _e187 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_34), (&param_35), (&param_36));
    let _e190 = (*p_6);
    param_37 = _e190;
    param_38 = 16i;
    param_39 = 17u;
    let _e191 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_37), (&param_38), (&param_39));
    round1_ = (((0.625f * _e184) + (0.25f * _e187)) + (0.125f * _e191));
    let _e194 = (*p_6);
    param_40 = _e194;
    param_41 = 6i;
    param_42 = 19u;
    let _e195 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_40), (&param_41), (&param_42));
    let _e197 = (*p_6);
    param_43 = _e197;
    param_44 = 12i;
    param_45 = 23u;
    let _e198 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_43), (&param_44), (&param_45));
    let _e201 = (*p_6);
    param_46 = _e201;
    param_47 = 24i;
    param_48 = 29u;
    let _e202 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_46), (&param_47), (&param_48));
    wear = (((0.55f * _e195) + (0.3f * _e198)) + (0.15f * _e202));
    let _e205 = (*p_6);
    param_49 = _e205;
    param_50 = 4i;
    param_51 = 31u;
    let _e206 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_49), (&param_50), (&param_51));
    let _e207 = (*p_6);
    param_52 = _e207;
    param_53 = 8i;
    param_54 = 37u;
    let _e208 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_52), (&param_53), (&param_54));
    place_1 = (_e206 + (0.35f * _e208));
    let _e211 = smooth1_;
    mass = clamp((0.5f + (0.75f * _e211)), 0f, 1f);
    let _e215 = round1_;
    let _e216 = mass;
    shape = clamp(((mix(_e215, 1f, (_e216 * 0.55f)) - 0.35f) / 0.6f), 0f, 1f);
    let _e222 = shape;
    let _e223 = wear;
    let _e227 = (*p_6);
    param_55 = vec3<i32>((_e227 * 64f));
    param_56 = 64i;
    param_57 = 41u;
    let _e230 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_55), (&param_56), (&param_57));
    let _e232 = place_1;
    return vec4<f32>(_e222, clamp(((_e223 - 0.15f) / 0.7f), 0f, 1f), _e230.x, clamp((0.5f + (0.8f * _e232)), 0f, 1f));
}

fn main_1() {
    var at_1: vec2<i32>;
    var slice: vec2<i32>;
    var param_58: vec3<f32>;
    var param_59: vec2<f32>;
    var part_1: i32;
    var size: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var far_1: vec4<f32>;
    var eye_2: vec3<f32>;
    var ray_2: vec3<f32>;
    var span_1: vec2<f32>;
    var param_60: vec3<f32>;
    var param_61: vec3<f32>;
    var seen_1: bool;
    var y_2: i32;
    var x_1: i32;
    var at_2: vec2<i32>;
    var d_2: f32;
    var hit: vec4<f32>;
    var local_5: vec4<f32>;
    var param_62: vec2<f32>;
    var param_63: vec3<f32>;
    var param_64: vec3<f32>;
    var param_65: vec2<f32>;
    var param_66: f32;

    let _e159 = unnamed.fogData[52i][3u];
    if (i32(_e159) == 0i) {
        let _e162 = gl_FragCoord_1;
        at_1 = vec2<i32>(_e162.xy);
        let _e165 = at_1;
        slice = (_e165 >> vec2<u32>(vec2(6i)));
        let _e169 = at_1;
        let _e172 = vec2<f32>((_e169 & vec2(63i)));
        let _e174 = slice[1u];
        let _e177 = slice[0u];
        param_58 = ((vec3<f32>(_e172.x, _e172.y, f32(((_e174 * 8i) + _e177))) + vec3(0.5f)) / vec3(64f));
        let _e187 = noise_u0028_vf3_u003b((&param_58));
        pixel = _e187;
        return;
    }
    let _e191 = unnamed.fogData[52i][3u];
    if (i32(_e191) == 1i) {
        let _e194 = gl_FragCoord_1;
        param_59 = _e194.xy;
        let _e196 = shadow_u0028_vf2_u003b((&param_59));
        pixel = _e196;
        return;
    }
    let _e200 = unnamed.fogData[50i][2u];
    part_1 = select(2i, 4i, (_e200 > 0f));
    let _e203 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e203);
    let _e205 = part_1;
    let _e206 = gl_FragCoord_1;
    texel_1 = (vec2(_e205) * vec2<i32>(_e206.xy));
    let _e211 = texel_1;
    let _e213 = part_1;
    let _e218 = size;
    ndc = ((((vec2<f32>(_e211) + vec2((0.5f * f32(_e213)))) / vec2<f32>(_e218)) * 2f) - vec2(1f));
    let _e225 = ndc[1u];
    ndc[1u] = -(_e225);
    let _e230 = unnamed.fogMatrices[0i];
    let _e231 = ndc;
    far_1 = (_e230 * vec4<f32>(_e231.x, _e231.y, 0f, 1f));
    let _e238 = unnamed.fogData[0i];
    eye_2 = _e238.xyz;
    let _e240 = far_1;
    let _e243 = far_1[3u];
    let _e246 = eye_2;
    ray_2 = normalize(((_e240.xyz / vec3(_e243)) - _e246));
    let _e249 = eye_2;
    param_60 = _e249;
    let _e250 = ray_2;
    param_61 = _e250;
    let _e251 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_60), (&param_61));
    span_1 = _e251;
    let _e253 = span_1[1u];
    let _e255 = span_1[0u];
    if (_e253 <= _e255) {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    seen_1 = false;
    y_2 = -4i;
    loop {
        let _e257 = y_2;
        let _e259 = seen_1;
        if ((_e257 <= 5i) && !(_e259)) {
            x_1 = -4i;
            loop {
                let _e262 = x_1;
                let _e264 = seen_1;
                if ((_e262 <= 5i) && !(_e264)) {
                    let _e267 = texel_1;
                    let _e268 = x_1;
                    let _e269 = y_2;
                    let _e271 = part_1;
                    let _e277 = size;
                    at_2 = clamp((_e267 + ((vec2<i32>(_e268, _e269) * vec2(_e271)) / vec2(2i))), vec2<i32>(0i, 0i), (_e277 - vec2(1i)));
                    let _e281 = at_2;
                    let _e282 = textureLoad(sceneDepthTexture, _e281, 0i);
                    d_2 = _e282.x;
                    let _e284 = d_2;
                    if (_e284 > 0f) {
                        let _e288 = unnamed.fogMatrices[0i];
                        let _e289 = ndc;
                        let _e290 = d_2;
                        hit = (_e288 * vec4<f32>(_e289.x, _e289.y, _e290, 1f));
                        let _e295 = hit;
                        let _e298 = hit[3u];
                        let _e301 = eye_2;
                        let _e303 = ray_2;
                        let _e306 = span_1[1u];
                        seen_1 = (dot(((_e295.xyz / vec3(_e298)) - _e301), _e303) >= _e306);
                    } else {
                        seen_1 = true;
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e308 = x_1;
                    x_1 = (_e308 + 3i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e310 = y_2;
            y_2 = (_e310 + 3i);
        }
    }
    let _e312 = seen_1;
    if _e312 {
        let _e313 = gl_FragCoord_1;
        param_62 = _e313.xy;
        let _e315 = dither_u0028_vf2_u003b((&param_62));
        let _e319 = unnamed.fogData[52i][3u];
        let _e323 = eye_2;
        param_63 = _e323;
        let _e324 = ray_2;
        param_64 = _e324;
        let _e325 = span_1;
        param_65 = _e325;
        param_66 = fract((_e315 + fract(_e319)));
        let _e326 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_63), (&param_64), (&param_65), (&param_66));
        local_5 = _e326;
    } else {
        local_5 = vec4<f32>(0f, 0f, 0f, -10000f);
    }
    let _e327 = local_5;
    pixel = _e327;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
