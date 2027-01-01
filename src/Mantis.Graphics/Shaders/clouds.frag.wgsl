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

    let _e150 = (*p)[1u];
    let _e154 = unnamed.fogData[6i][0u];
    let _e159 = unnamed.fogData[6i][1u];
    h = ((_e150 - _e154) / _e159);
    let _e161 = h;
    let _e163 = h;
    if ((_e161 <= 0f) || (_e163 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e167 = (*p)[0u];
    let _e171 = unnamed.fogData[7i][0u];
    let _e174 = (*p)[1u];
    let _e178 = unnamed.fogData[6i][0u];
    let _e181 = (*p)[2u];
    let _e185 = unnamed.fogData[7i][1u];
    let _e191 = unnamed.fogData[7i][2u];
    q = (vec3<f32>((_e167 - _e171), (_e174 - _e178), (_e181 - _e185)) / vec3(_e191));
    let _e194 = q;
    let _e196 = (_e194.xz * 0.23f);
    let _e200 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e196.x, _e196.y, 0.13f), 0f);
    let _e203 = q;
    let _e206 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e203.xz) * 0.57f);
    let _e210 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e206.x, _e206.y, 0.71f), 0f);
    field = ((0.62f * _e200.w) + (0.38f * _e210.w));
    let _e214 = field;
    let _e218 = unnamed.fogData[50i][0u];
    let _e223 = unnamed.fogData[50i][1u];
    place = clamp(((_e214 - _e218) * _e223), 0f, 1f);
    let _e226 = place;
    if (_e226 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e228 = place;
    let _e232 = unnamed.fogData[49i][0u];
    top = (0.25f + (_e228 * mix(0.25f, 0.75f, _e232)));
    let _e236 = h;
    let _e237 = top;
    y = (_e236 / _e237);
    let _e239 = y;
    if (_e239 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e244 = unnamed.fogData[49i][0u];
    let _e246 = h;
    spread = (smoothstep(0.55f, 1f, _e244) * smoothstep(0.6f, 0.85f, _e246));
    let _e249 = h;
    let _e253 = unnamed.fogData[49i][0u];
    let _e258 = unnamed.fogData[49i][0u];
    let _e260 = q;
    let _e262 = (_e260.xz * 0.9f);
    let _e266 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e262.x, _e262.y, 0.37f), 0f);
    fold = (_e249 - (((0.1f * _e253) * _e258) * _e266.x));
    let _e270 = place;
    let _e272 = spread;
    let _e273 = place;
    let _e276 = y;
    let _e277 = y;
    let _e284 = unnamed.fogData[49i][0u];
    let _e289 = unnamed.fogData[49i][0u];
    let _e292 = fold;
    body = ((mix(sqrt(_e270), 1f, (_e272 * _e273)) * (1f - (_e276 * _e277))) * smoothstep(0f, (0.05f + ((0.12f * _e284) * _e289)), _e292));
    let _e295 = body;
    if (_e295 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e300 = unnamed.fogData[49i][1u];
    let _e303 = q[1u];
    q[1u] = (_e303 - (0.1f * _e300));
    let _e306 = body;
    let _e307 = q;
    let _e309 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e307 * 0.62f), 0f);
    left = (_e306 - (0.7f * (1f - _e309.x)));
    let _e314 = left;
    if (_e314 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e316 = (*detail);
    if (_e316 > 0i) {
        let _e318 = (*detail);
        if (_e318 > 1i) {
            let _e320 = q;
            let _e322 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e320 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local = (1f - _e322.y);
        } else {
            local = 0.45f;
        }
        let _e325 = local;
        let _e327 = left;
        left = (_e327 - (0.3f * _e325));
    }
    let _e332 = unnamed.fogData[6i][3u];
    let _e333 = left;
    let _e340 = unnamed.fogData[49i][0u];
    let _e343 = h;
    density = ((_e332 * clamp((7f * _e333), 0f, 1f)) * mix((0.6f - (0.35f * _e340)), 1f, smoothstep(0f, 0.3f, _e343)));
    let _e347 = density;
    let _e352 = unnamed.fogData[6i][3u];
    let _e356 = unnamed.fogData[6i][1u];
    let _e358 = top;
    let _e359 = h;
    let _e362 = place;
    return vec2<f32>(max(_e347, 0f), (((_e352 * _e356) * (_e358 - _e359)) * _e362));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e138 = (*g);
    let _e139 = (*g);
    let _e142 = (*g);
    let _e144 = (*c);
    d = ((1f + (_e138 * _e139)) - ((2f * _e142) * _e144));
    let _e147 = (*g);
    let _e148 = (*g);
    let _e151 = d;
    let _e153 = d;
    return ((1f - (_e147 * _e148)) / ((12.566371f * _e151) * sqrt(_e153)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye: ptr<function, vec3<f32>>, ray: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset: ptr<function, f32>) -> vec4<f32> {
    var l: vec3<f32>;
    var local_1: vec3<f32>;
    var facing: f32;
    var sun: vec3<f32>;
    var local_2: vec3<f32>;
    var reach: f32;
    var least: f32;
    var steps: f32;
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
    var param_12: vec3<f32>;
    var param_13: i32;
    var param_14: vec3<f32>;
    var param_15: i32;
    var param_16: vec3<f32>;
    var param_17: i32;
    var param_18: vec3<f32>;
    var param_19: i32;
    var param_20: vec3<f32>;
    var param_21: i32;
    var param_22: vec3<f32>;
    var param_23: i32;
    var beam: vec3<f32>;
    var lit: vec3<f32>;
    var pass_: f32;
    var share: f32;
    var cover: f32;
    var away: f32;
    var seen: f32;

    let _e198 = unnamed.fogData[1i];
    let _e202 = unnamed.fogData[1i];
    if (dot(_e198.xyz, _e202.xyz) > 0.000000000001f) {
        let _e208 = unnamed.fogData[1i];
        local_1 = normalize(_e208.xyz);
    } else {
        local_1 = vec3<f32>(0f, 0f, 0f);
    }
    let _e211 = local_1;
    l = _e211;
    let _e212 = (*ray);
    let _e213 = l;
    facing = dot(_e212, _e213);
    let _e216 = l[1u];
    if (_e216 > 0f) {
        let _e221 = unnamed.fogData[4i][0u];
        let _e225 = unnamed.fogData[48i];
        let _e229 = l[1u];
        local_2 = ((_e225.xyz * (3.1415927f * _e221)) * smoothstep(0f, 0.02f, _e229));
    } else {
        local_2 = vec3<f32>(0f, 0f, 0f);
    }
    let _e232 = local_2;
    sun = _e232;
    let _e234 = (*span)[1u];
    let _e236 = (*span)[0u];
    reach = (_e234 - _e236);
    let _e241 = unnamed.fogData[6i][3u];
    let _e247 = unnamed.fogData[7i][2u];
    least = min((0.2f / max(_e241, 0.000001f)), (0.012f * _e247));
    let _e250 = reach;
    let _e251 = least;
    let _e257 = unnamed.fogData[4i][2u];
    steps = clamp((_e250 / max(_e251, 0.000001f)), 6f, floor((24f + (2f * _e257))));
    let _e263 = (*span)[1u];
    let _e265 = (*span)[0u];
    let _e267 = (*span)[1u];
    ratio = clamp((_e263 / max(_e265, (0.02f * _e267))), 1.01f, 50f);
    let _e273 = (*span)[0u];
    let _e274 = reach;
    let _e275 = ratio;
    behind = (_e273 - (_e274 / (_e275 - 1f)));
    let _e279 = ratio;
    let _e280 = steps;
    grow = (pow(_e279, (1f / _e280)) - 1f);
    let _e285 = (*span)[0u];
    let _e286 = (*offset);
    let _e288 = (*span)[0u];
    let _e289 = behind;
    let _e292 = grow;
    t = (_e285 + ((_e286 * (_e288 - _e289)) * _e292));
    inside = 0i;
    light = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param = 0.78f;
    let _e295 = facing;
    param_1 = _e295;
    let _e296 = cloudPhase_u0028_f1_u003b_f1_u003b((&param), (&param_1));
    param_2 = -0.25f;
    let _e298 = facing;
    param_3 = _e298;
    let _e299 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_2), (&param_3));
    param_4 = 0.4f;
    let _e302 = facing;
    param_5 = _e302;
    let _e303 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_4), (&param_5));
    param_6 = -0.12f;
    let _e305 = facing;
    param_7 = _e305;
    let _e306 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_6), (&param_7));
    round_ = vec3<f32>(((0.68f * _e296) + (0.32f * _e299)), ((0.68f * _e303) + (0.32f * _e306)), 0.07957747f);
    k = 0i;
    loop {
        let _e310 = k;
        if (_e310 < 640i) {
            let _e312 = t;
            let _e314 = (*span)[1u];
            let _e316 = clear;
            if ((_e312 >= _e314) || (_e316 < 0.01f)) {
                break;
            }
            let _e319 = t;
            let _e320 = behind;
            let _e322 = grow;
            dt = ((_e319 - _e320) * _e322);
            let _e324 = (*eye);
            let _e325 = (*ray);
            let _e326 = t;
            p_1 = (_e324 + (_e325 * _e326));
            let _e329 = inside;
            if (_e329 == 0i) {
                let _e331 = p_1;
                param_8 = _e331;
                param_9 = 0i;
                let _e332 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_8), (&param_9));
                if (_e332.x <= 0f) {
                    let _e335 = dt;
                    let _e336 = t;
                    t = (_e336 + _e335);
                } else {
                    inside = 8i;
                    let _e338 = t;
                    let _e339 = dt;
                    let _e343 = (*span)[0u];
                    let _e344 = (*offset);
                    let _e346 = dt;
                    t = max((_e338 - (0.75f * _e339)), (_e343 + ((_e344 * 0.25f) * _e346)));
                }
                continue;
            }
            let _e350 = dt;
            let _e353 = (*span)[1u];
            let _e354 = t;
            dt = min((0.25f * _e350), (_e353 - _e354));
            let _e357 = t;
            let _e358 = behind;
            let _e361 = grow;
            let _e363 = t;
            t = (_e363 + ((0.25f * (_e357 - _e358)) * _e361));
            let _e365 = p_1;
            param_10 = _e365;
            param_11 = 2i;
            let _e366 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_10), (&param_11));
            here = _e366;
            let _e368 = here[0u];
            density_1 = _e368;
            let _e369 = density_1;
            if (_e369 > 0f) {
                local_3 = 8i;
            } else {
                let _e371 = inside;
                local_3 = (_e371 - 1i);
            }
            let _e373 = local_3;
            inside = _e373;
            let _e374 = density_1;
            if (_e374 <= 0f) {
                continue;
            }
            depth = 0f;
            at = 0f;
            let _e379 = unnamed.fogData[6i][1u];
            stride = (0.035f * _e379);
            let _e382 = sun[0u];
            let _e384 = sun[1u];
            let _e387 = sun[2u];
            if (((_e382 + _e384) + _e387) > 0f) {
                let _e390 = p_1;
                let _e391 = l;
                let _e392 = at;
                let _e393 = stride;
                param_12 = (_e390 + (_e391 * (_e392 + (0.5f * _e393))));
                param_13 = 2i;
                let _e398 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_12), (&param_13));
                let _e400 = stride;
                let _e402 = depth;
                depth = (_e402 + (_e398.x * _e400));
                let _e404 = stride;
                let _e405 = at;
                at = (_e405 + _e404);
                let _e407 = stride;
                stride = (_e407 * 1.75f);
                let _e409 = p_1;
                let _e410 = l;
                let _e411 = at;
                let _e412 = stride;
                param_14 = (_e409 + (_e410 * (_e411 + (0.5f * _e412))));
                param_15 = 2i;
                let _e417 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_14), (&param_15));
                let _e419 = stride;
                let _e421 = depth;
                depth = (_e421 + (_e417.x * _e419));
                let _e423 = stride;
                let _e424 = at;
                at = (_e424 + _e423);
                let _e426 = stride;
                stride = (_e426 * 1.75f);
                let _e428 = p_1;
                let _e429 = l;
                let _e430 = at;
                let _e431 = stride;
                param_16 = (_e428 + (_e429 * (_e430 + (0.5f * _e431))));
                param_17 = 1i;
                let _e436 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_16), (&param_17));
                let _e438 = stride;
                let _e440 = depth;
                depth = (_e440 + (_e436.x * _e438));
                let _e442 = stride;
                let _e443 = at;
                at = (_e443 + _e442);
                let _e445 = stride;
                stride = (_e445 * 1.75f);
                let _e447 = p_1;
                let _e448 = l;
                let _e449 = at;
                let _e450 = stride;
                param_18 = (_e447 + (_e448 * (_e449 + (0.5f * _e450))));
                param_19 = 1i;
                let _e455 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_18), (&param_19));
                let _e457 = stride;
                let _e459 = depth;
                depth = (_e459 + (_e455.x * _e457));
                let _e461 = stride;
                let _e462 = at;
                at = (_e462 + _e461);
                let _e464 = stride;
                stride = (_e464 * 1.75f);
                let _e466 = p_1;
                let _e467 = l;
                let _e468 = at;
                let _e469 = stride;
                param_20 = (_e466 + (_e467 * (_e468 + (0.5f * _e469))));
                param_21 = 1i;
                let _e474 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_20), (&param_21));
                let _e476 = stride;
                let _e478 = depth;
                depth = (_e478 + (_e474.x * _e476));
                let _e480 = stride;
                let _e481 = at;
                at = (_e481 + _e480);
                let _e483 = stride;
                stride = (_e483 * 1.75f);
                let _e485 = p_1;
                let _e486 = l;
                let _e487 = at;
                let _e488 = stride;
                param_22 = (_e485 + (_e486 * (_e487 + (0.5f * _e488))));
                param_23 = 1i;
                let _e493 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_22), (&param_23));
                let _e495 = stride;
                let _e497 = depth;
                depth = (_e497 + (_e493.x * _e495));
                let _e499 = stride;
                let _e500 = at;
                at = (_e500 + _e499);
                let _e502 = stride;
                stride = (_e502 * 1.75f);
            }
            let _e504 = depth;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e504))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e509 = sun;
            let _e510 = beam;
            let _e511 = round_;
            lit = (_e509 * dot(_e510, _e511));
            let _e516 = unnamed.fogData[5i];
            let _e520 = unnamed.fogData[52i];
            let _e524 = here[1u];
            let _e530 = lit;
            lit = (_e530 + ((_e516.xyz + _e520.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e524))))));
            let _e532 = density_1;
            let _e534 = dt;
            pass_ = exp((-(_e532) * _e534));
            let _e537 = clear;
            let _e538 = pass_;
            share = (_e537 * (1f - _e538));
            let _e541 = share;
            let _e542 = lit;
            let _e544 = light;
            light = (_e544 + (_e542 * _e541));
            let _e546 = share;
            let _e547 = p_1;
            let _e548 = (*eye);
            let _e551 = far;
            far = (_e551 + (_e546 * distance(_e547, _e548)));
            let _e553 = pass_;
            let _e554 = clear;
            clear = (_e554 * _e553);
            continue;
        } else {
            break;
        }
        continuing {
            let _e556 = k;
            k = (_e556 + 1i);
        }
    }
    let _e558 = clear;
    cover = (1f - _e558);
    let _e560 = cover;
    if (_e560 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e562 = far;
    let _e563 = cover;
    let _e568 = unnamed.fogData[49i][2u];
    away = ((_e562 / _e563) / _e568);
    let _e570 = away;
    let _e572 = away;
    let _e575 = away;
    seen = (exp(((-6f * _e570) * _e572)) * (1f - smoothstep(0.75f, 1f, _e575)));
    let _e579 = light;
    let _e580 = seen;
    let _e581 = (_e579 * _e580);
    let _e582 = cover;
    let _e583 = seen;
    return vec4<f32>(_e581.x, _e581.y, _e581.z, (1f - (_e582 * _e583)));
}

fn dither_u0028_vf2_u003b(p_2: ptr<function, vec2<f32>>) -> f32 {
    let _e136 = (*p_2);
    return fract((52.982918f * fract(dot(_e136, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_1: ptr<function, vec3<f32>>, ray_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low: f32;
    var high: f32;
    var local_4: vec2<f32>;
    var a: f32;
    var b: f32;

    let _e145 = unnamed.fogData[6i][0u];
    let _e147 = (*eye_1)[1u];
    low = (_e145 - _e147);
    let _e149 = low;
    let _e153 = unnamed.fogData[6i][1u];
    high = (_e149 + _e153);
    let _e156 = (*ray_1)[1u];
    if (abs(_e156) < 0.00001f) {
        let _e159 = low;
        let _e161 = high;
        if ((_e159 < 0f) && (_e161 > 0f)) {
            let _e167 = unnamed.fogData[49i][2u];
            local_4 = vec2<f32>(0f, _e167);
        } else {
            local_4 = vec2<f32>(0f, 0f);
        }
        let _e169 = local_4;
        return _e169;
    }
    let _e170 = low;
    let _e172 = (*ray_1)[1u];
    a = (_e170 / _e172);
    let _e174 = high;
    let _e176 = (*ray_1)[1u];
    b = (_e174 / _e176);
    let _e178 = a;
    let _e179 = b;
    let _e182 = a;
    let _e183 = b;
    let _e188 = unnamed.fogData[49i][2u];
    return vec2<f32>(max(min(_e178, _e179), 0f), min(max(_e182, _e183), _e188));
}

fn shadow_u0028_vf2_u003b(texel: ptr<function, vec2<f32>>) -> vec4<f32> {
    var l_1: vec3<f32>;
    var p_3: vec3<f32>;
    var along: vec3<f32>;
    var part: vec4<f32>;
    var k_1: i32;
    var t_1: vec4<f32>;
    var param_24: vec3<f32>;
    var param_25: i32;
    var param_26: vec3<f32>;
    var param_27: i32;
    var param_28: vec3<f32>;
    var param_29: i32;
    var param_30: vec3<f32>;
    var param_31: i32;

    let _e152 = unnamed.fogData[1i];
    l_1 = normalize(_e152.xyz);
    let _e158 = unnamed.fogData[51i][0u];
    let _e160 = (*texel)[0u];
    let _e164 = unnamed.fogData[51i][2u];
    let _e170 = unnamed.fogData[6i][0u];
    let _e174 = unnamed.fogData[51i][1u];
    let _e176 = (*texel)[1u];
    let _e180 = unnamed.fogData[51i][2u];
    p_3 = vec3<f32>((_e158 + (_e160 / _e164)), _e170, (_e174 + (_e176 / _e180)));
    let _e184 = l_1;
    let _e188 = unnamed.fogData[6i][1u];
    let _e190 = l_1[1u];
    along = (_e184 * (_e188 / _e190));
    part = vec4<f32>(0f, 0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e193 = k_1;
        if (_e193 < 8i) {
            let _e195 = k_1;
            t_1 = ((vec4(f32(_e195)) + vec4<f32>(0.5f, 8.5f, 16.5f, 24.5f)) / vec4(32f));
            let _e201 = p_3;
            let _e202 = along;
            let _e204 = t_1[0u];
            param_24 = (_e201 + (_e202 * _e204));
            param_25 = 1i;
            let _e207 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_24), (&param_25));
            let _e210 = part[0u];
            part[0u] = (_e210 + _e207.x);
            let _e213 = p_3;
            let _e214 = along;
            let _e216 = t_1[1u];
            param_26 = (_e213 + (_e214 * _e216));
            param_27 = 1i;
            let _e219 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_26), (&param_27));
            let _e222 = part[1u];
            part[1u] = (_e222 + _e219.x);
            let _e225 = p_3;
            let _e226 = along;
            let _e228 = t_1[2u];
            param_28 = (_e225 + (_e226 * _e228));
            param_29 = 1i;
            let _e231 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_28), (&param_29));
            let _e234 = part[2u];
            part[2u] = (_e234 + _e231.x);
            let _e237 = p_3;
            let _e238 = along;
            let _e240 = t_1[3u];
            param_30 = (_e237 + (_e238 * _e240));
            param_31 = 1i;
            let _e243 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_30), (&param_31));
            let _e246 = part[3u];
            part[3u] = (_e246 + _e243.x);
            continue;
        } else {
            break;
        }
        continuing {
            let _e249 = k_1;
            k_1 = (_e249 + 1i);
        }
    }
    let _e251 = along;
    let _e254 = part;
    part = (_e254 * (length(_e251) / 32f));
    let _e257 = part[0u];
    let _e259 = part[1u];
    let _e262 = part[2u];
    let _e265 = part[3u];
    let _e268 = part[1u];
    let _e270 = part[2u];
    let _e273 = part[3u];
    let _e276 = part[2u];
    let _e278 = part[3u];
    let _e281 = part[3u];
    return vec4<f32>((((_e257 + _e259) + _e262) + _e265), ((_e268 + _e270) + _e273), (_e276 + _e278), _e281);
}

fn random3_u0028_vi3_u003b_i1_u003b_u1_u003b(cell: ptr<function, vec3<i32>>, cells: ptr<function, i32>, seed: ptr<function, u32>) -> vec3<f32> {
    var v: vec3<u32>;

    let _e139 = (*cell);
    let _e140 = (*cells);
    let _e144 = (*cells);
    let _e148 = (*seed);
    let _e149 = (*seed);
    let _e151 = (*seed);
    v = ((bitcast<vec3<u32>>((_e139 + vec3(_e140))) % vec3(bitcast<u32>(_e144))) + vec3<u32>(_e148, (_e149 * 7u), (_e151 * 13u)));
    let _e155 = v;
    v = ((_e155 * vec3(1664525u)) + vec3(1013904223u));
    let _e161 = v[1u];
    let _e163 = v[2u];
    let _e166 = v[0u];
    v[0u] = (_e166 + (_e161 * _e163));
    let _e170 = v[2u];
    let _e172 = v[0u];
    let _e175 = v[1u];
    v[1u] = (_e175 + (_e170 * _e172));
    let _e179 = v[0u];
    let _e181 = v[1u];
    let _e184 = v[2u];
    v[2u] = (_e184 + (_e179 * _e181));
    let _e187 = v;
    let _e191 = v;
    v = (_e191 ^ (_e187 >> vec3<u32>(vec3(16u))));
    let _e194 = v[1u];
    let _e196 = v[2u];
    let _e199 = v[0u];
    v[0u] = (_e199 + (_e194 * _e196));
    let _e203 = v[2u];
    let _e205 = v[0u];
    let _e208 = v[1u];
    v[1u] = (_e208 + (_e203 * _e205));
    let _e212 = v[0u];
    let _e214 = v[1u];
    let _e217 = v[2u];
    v[2u] = (_e217 + (_e212 * _e214));
    let _e220 = v;
    return (vec3<f32>((_e220 >> vec3<u32>(vec3(8u)))) / vec3(16777216f));
}

fn cellular_u0028_vf3_u003b_i1_u003b_u1_u003b(p_4: ptr<function, vec3<f32>>, cells_1: ptr<function, i32>, seed_1: ptr<function, u32>) -> f32 {
    var home: vec3<i32>;
    var f: vec3<f32>;
    var least_1: f32;
    var z: i32;
    var y_1: i32;
    var x: i32;
    var side: vec3<i32>;
    var d_1: vec3<f32>;
    var param_32: vec3<i32>;
    var param_33: i32;
    var param_34: u32;

    let _e149 = (*cells_1);
    let _e151 = (*p_4);
    (*p_4) = (_e151 * f32(_e149));
    let _e153 = (*p_4);
    home = vec3<i32>(floor(_e153));
    let _e156 = (*p_4);
    let _e157 = home;
    f = (_e156 - vec3<f32>(_e157));
    least_1 = 1f;
    z = -1i;
    loop {
        let _e160 = z;
        if (_e160 <= 1i) {
            y_1 = -1i;
            loop {
                let _e162 = y_1;
                if (_e162 <= 1i) {
                    x = -1i;
                    loop {
                        let _e164 = x;
                        if (_e164 <= 1i) {
                            let _e166 = x;
                            let _e167 = y_1;
                            let _e168 = z;
                            side = vec3<i32>(_e166, _e167, _e168);
                            let _e170 = side;
                            let _e172 = home;
                            let _e173 = side;
                            param_32 = (_e172 + _e173);
                            let _e175 = (*cells_1);
                            param_33 = _e175;
                            let _e176 = (*seed_1);
                            param_34 = _e176;
                            let _e177 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_32), (&param_33), (&param_34));
                            let _e179 = f;
                            d_1 = ((vec3<f32>(_e170) + _e177) - _e179);
                            let _e181 = least_1;
                            let _e182 = d_1;
                            let _e183 = d_1;
                            least_1 = min(_e181, dot(_e182, _e183));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e186 = x;
                            x = (_e186 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e188 = y_1;
                    y_1 = (_e188 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e190 = z;
            z = (_e190 + 1i);
        }
    }
    let _e192 = least_1;
    return (1f - sqrt(_e192));
}

fn gradient_u0028_vf3_u003b_i1_u003b_u1_u003b(p_5: ptr<function, vec3<f32>>, cells_2: ptr<function, i32>, seed_2: ptr<function, u32>) -> f32 {
    var home_1: vec3<i32>;
    var f_1: vec3<f32>;
    var s: vec3<f32>;
    var i: i32;
    var side_1: vec3<i32>;
    var corner: array<f32, 8>;
    var param_35: vec3<i32>;
    var param_36: i32;
    var param_37: u32;

    let _e147 = (*cells_2);
    let _e149 = (*p_5);
    (*p_5) = (_e149 * f32(_e147));
    let _e151 = (*p_5);
    home_1 = vec3<i32>(floor(_e151));
    let _e154 = (*p_5);
    let _e155 = home_1;
    f_1 = (_e154 - vec3<f32>(_e155));
    let _e158 = f_1;
    let _e159 = f_1;
    let _e161 = f_1;
    let _e163 = f_1;
    let _e164 = f_1;
    s = (((_e158 * _e159) * _e161) * ((_e163 * ((_e164 * 6f) - vec3(15f))) + vec3(10f)));
    i = 0i;
    loop {
        let _e172 = i;
        if (_e172 < 8i) {
            let _e174 = i;
            let _e176 = i;
            let _e180 = i;
            side_1 = vec3<i32>((_e174 & 1i), ((_e176 >> u32(1i)) & 1i), (_e180 >> u32(2i)));
            let _e184 = i;
            let _e185 = home_1;
            let _e186 = side_1;
            param_35 = (_e185 + _e186);
            let _e188 = (*cells_2);
            param_36 = _e188;
            let _e189 = (*seed_2);
            param_37 = _e189;
            let _e190 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_35), (&param_36), (&param_37));
            let _e194 = f_1;
            let _e195 = side_1;
            corner[_e184] = dot(((_e190 * 2f) - vec3(1f)), (_e194 - vec3<f32>(_e195)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e200 = i;
            i = (_e200 + 1i);
        }
    }
    let _e203 = corner[0i];
    let _e205 = corner[1i];
    let _e207 = s[0u];
    let _e210 = corner[2i];
    let _e212 = corner[3i];
    let _e214 = s[0u];
    let _e217 = s[1u];
    let _e220 = corner[4i];
    let _e222 = corner[5i];
    let _e224 = s[0u];
    let _e227 = corner[6i];
    let _e229 = corner[7i];
    let _e231 = s[0u];
    let _e234 = s[1u];
    let _e237 = s[2u];
    return mix(mix(mix(_e203, _e205, _e207), mix(_e210, _e212, _e214), _e217), mix(mix(_e220, _e222, _e224), mix(_e227, _e229, _e231), _e234), _e237);
}

fn noise_u0028_vf3_u003b(p_6: ptr<function, vec3<f32>>) -> vec4<f32> {
    var smooth1_: f32;
    var param_38: vec3<f32>;
    var param_39: i32;
    var param_40: u32;
    var param_41: vec3<f32>;
    var param_42: i32;
    var param_43: u32;
    var param_44: vec3<f32>;
    var param_45: i32;
    var param_46: u32;
    var round1_: f32;
    var param_47: vec3<f32>;
    var param_48: i32;
    var param_49: u32;
    var param_50: vec3<f32>;
    var param_51: i32;
    var param_52: u32;
    var param_53: vec3<f32>;
    var param_54: i32;
    var param_55: u32;
    var wear: f32;
    var param_56: vec3<f32>;
    var param_57: i32;
    var param_58: u32;
    var param_59: vec3<f32>;
    var param_60: i32;
    var param_61: u32;
    var param_62: vec3<f32>;
    var param_63: i32;
    var param_64: u32;
    var place_1: f32;
    var param_65: vec3<f32>;
    var param_66: i32;
    var param_67: u32;
    var param_68: vec3<f32>;
    var param_69: i32;
    var param_70: u32;
    var mass: f32;
    var shape: f32;
    var param_71: vec3<i32>;
    var param_72: i32;
    var param_73: u32;

    let _e178 = (*p_6);
    param_38 = _e178;
    param_39 = 4i;
    param_40 = 3u;
    let _e179 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_38), (&param_39), (&param_40));
    let _e180 = (*p_6);
    param_41 = _e180;
    param_42 = 8i;
    param_43 = 5u;
    let _e181 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_41), (&param_42), (&param_43));
    let _e184 = (*p_6);
    param_44 = _e184;
    param_45 = 16i;
    param_46 = 7u;
    let _e185 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_44), (&param_45), (&param_46));
    smooth1_ = ((_e179 + (0.5f * _e181)) + (0.25f * _e185));
    let _e188 = (*p_6);
    param_47 = _e188;
    param_48 = 4i;
    param_49 = 11u;
    let _e189 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_47), (&param_48), (&param_49));
    let _e191 = (*p_6);
    param_50 = _e191;
    param_51 = 8i;
    param_52 = 13u;
    let _e192 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_50), (&param_51), (&param_52));
    let _e195 = (*p_6);
    param_53 = _e195;
    param_54 = 16i;
    param_55 = 17u;
    let _e196 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_53), (&param_54), (&param_55));
    round1_ = (((0.625f * _e189) + (0.25f * _e192)) + (0.125f * _e196));
    let _e199 = (*p_6);
    param_56 = _e199;
    param_57 = 6i;
    param_58 = 19u;
    let _e200 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_56), (&param_57), (&param_58));
    let _e202 = (*p_6);
    param_59 = _e202;
    param_60 = 12i;
    param_61 = 23u;
    let _e203 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_59), (&param_60), (&param_61));
    let _e206 = (*p_6);
    param_62 = _e206;
    param_63 = 24i;
    param_64 = 29u;
    let _e207 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_62), (&param_63), (&param_64));
    wear = (((0.55f * _e200) + (0.3f * _e203)) + (0.15f * _e207));
    let _e210 = (*p_6);
    param_65 = _e210;
    param_66 = 4i;
    param_67 = 31u;
    let _e211 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_65), (&param_66), (&param_67));
    let _e212 = (*p_6);
    param_68 = _e212;
    param_69 = 8i;
    param_70 = 37u;
    let _e213 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_68), (&param_69), (&param_70));
    place_1 = (_e211 + (0.35f * _e213));
    let _e216 = smooth1_;
    mass = clamp((0.5f + (0.75f * _e216)), 0f, 1f);
    let _e220 = round1_;
    let _e221 = mass;
    shape = clamp(((mix(_e220, 1f, (_e221 * 0.55f)) - 0.35f) / 0.6f), 0f, 1f);
    let _e227 = shape;
    let _e228 = wear;
    let _e232 = (*p_6);
    param_71 = vec3<i32>((_e232 * 64f));
    param_72 = 64i;
    param_73 = 41u;
    let _e235 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_71), (&param_72), (&param_73));
    let _e237 = place_1;
    return vec4<f32>(_e227, clamp(((_e228 - 0.15f) / 0.7f), 0f, 1f), _e235.x, clamp((0.5f + (0.8f * _e237)), 0f, 1f));
}

fn main_1() {
    var at_1: vec2<i32>;
    var slice: vec2<i32>;
    var param_74: vec3<f32>;
    var param_75: vec2<f32>;
    var part_1: i32;
    var size: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var far_1: vec4<f32>;
    var eye_2: vec3<f32>;
    var ray_2: vec3<f32>;
    var span_1: vec2<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var seen_1: bool;
    var y_2: i32;
    var row: i32;
    var x_1: vec4<i32>;
    var depths: vec4<f32>;
    var i_1: i32;
    var hit: vec4<f32>;
    var local_5: vec4<f32>;
    var param_78: vec2<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec2<f32>;
    var param_82: f32;

    let _e165 = unnamed.fogData[52i][3u];
    if (i32(_e165) == 0i) {
        let _e168 = gl_FragCoord_1;
        at_1 = vec2<i32>(_e168.xy);
        let _e171 = at_1;
        slice = (_e171 >> vec2<u32>(vec2(6i)));
        let _e175 = at_1;
        let _e178 = vec2<f32>((_e175 & vec2(63i)));
        let _e180 = slice[1u];
        let _e183 = slice[0u];
        param_74 = ((vec3<f32>(_e178.x, _e178.y, f32(((_e180 * 8i) + _e183))) + vec3(0.5f)) / vec3(64f));
        let _e193 = noise_u0028_vf3_u003b((&param_74));
        pixel = _e193;
        return;
    }
    let _e197 = unnamed.fogData[52i][3u];
    if (i32(_e197) == 1i) {
        let _e200 = gl_FragCoord_1;
        param_75 = _e200.xy;
        let _e202 = shadow_u0028_vf2_u003b((&param_75));
        pixel = _e202;
        return;
    }
    let _e206 = unnamed.fogData[50i][2u];
    part_1 = select(2i, 4i, (_e206 > 0f));
    let _e209 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e209);
    let _e211 = part_1;
    let _e212 = gl_FragCoord_1;
    texel_1 = (vec2(_e211) * vec2<i32>(_e212.xy));
    let _e217 = texel_1;
    let _e219 = part_1;
    let _e224 = size;
    ndc = ((((vec2<f32>(_e217) + vec2((0.5f * f32(_e219)))) / vec2<f32>(_e224)) * 2f) - vec2(1f));
    let _e231 = ndc[1u];
    ndc[1u] = -(_e231);
    let _e236 = unnamed.fogMatrices[0i];
    let _e237 = ndc;
    far_1 = (_e236 * vec4<f32>(_e237.x, _e237.y, 0f, 1f));
    let _e244 = unnamed.fogData[0i];
    eye_2 = _e244.xyz;
    let _e246 = far_1;
    let _e249 = far_1[3u];
    let _e252 = eye_2;
    ray_2 = normalize(((_e246.xyz / vec3(_e249)) - _e252));
    let _e255 = eye_2;
    param_76 = _e255;
    let _e256 = ray_2;
    param_77 = _e256;
    let _e257 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_76), (&param_77));
    span_1 = _e257;
    let _e259 = span_1[1u];
    let _e261 = span_1[0u];
    if (_e259 <= _e261) {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    seen_1 = false;
    y_2 = -4i;
    loop {
        let _e263 = y_2;
        let _e265 = seen_1;
        if ((_e263 <= 5i) && !(_e265)) {
            let _e269 = texel_1[1u];
            let _e270 = y_2;
            let _e271 = part_1;
            let _e276 = size[1u];
            row = clamp((_e269 + ((_e270 * _e271) / 2i)), 0i, (_e276 - 1i));
            let _e280 = texel_1[0u];
            let _e281 = part_1;
            let _e289 = size[0u];
            x_1 = clamp((vec4(_e280) + ((vec4<i32>(-4i, -1i, 2i, 5i) * vec4(_e281)) / vec4(2i))), vec4(0i), vec4((_e289 - 1i)));
            let _e295 = x_1[0u];
            let _e296 = row;
            let _e298 = textureLoad(sceneDepthTexture, vec2<i32>(_e295, _e296), 0i);
            let _e301 = x_1[1u];
            let _e302 = row;
            let _e304 = textureLoad(sceneDepthTexture, vec2<i32>(_e301, _e302), 0i);
            let _e307 = x_1[2u];
            let _e308 = row;
            let _e310 = textureLoad(sceneDepthTexture, vec2<i32>(_e307, _e308), 0i);
            let _e313 = x_1[3u];
            let _e314 = row;
            let _e316 = textureLoad(sceneDepthTexture, vec2<i32>(_e313, _e314), 0i);
            depths = vec4<f32>(_e298.x, _e304.x, _e310.x, _e316.x);
            let _e319 = depths;
            seen_1 = any((_e319 <= vec4<f32>(0f, 0f, 0f, 0f)));
            i_1 = 0i;
            loop {
                let _e322 = i_1;
                let _e324 = seen_1;
                if ((_e322 < 4i) && !(_e324)) {
                    let _e329 = unnamed.fogMatrices[0i];
                    let _e330 = ndc;
                    let _e331 = i_1;
                    let _e333 = depths[_e331];
                    hit = (_e329 * vec4<f32>(_e330.x, _e330.y, _e333, 1f));
                    let _e338 = hit;
                    let _e341 = hit[3u];
                    let _e344 = eye_2;
                    let _e346 = ray_2;
                    let _e349 = span_1[1u];
                    seen_1 = (dot(((_e338.xyz / vec3(_e341)) - _e344), _e346) >= _e349);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e351 = i_1;
                    i_1 = (_e351 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e353 = y_2;
            y_2 = (_e353 + 3i);
        }
    }
    let _e355 = seen_1;
    if _e355 {
        let _e356 = gl_FragCoord_1;
        param_78 = _e356.xy;
        let _e358 = dither_u0028_vf2_u003b((&param_78));
        let _e362 = unnamed.fogData[52i][3u];
        let _e366 = eye_2;
        param_79 = _e366;
        let _e367 = ray_2;
        param_80 = _e367;
        let _e368 = span_1;
        param_81 = _e368;
        param_82 = fract((_e358 + fract(_e362)));
        let _e369 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_79), (&param_80), (&param_81), (&param_82));
        local_5 = _e369;
    } else {
        local_5 = vec4<f32>(0f, 0f, 0f, -10000f);
    }
    let _e370 = local_5;
    pixel = _e370;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
